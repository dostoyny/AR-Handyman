using UnityEngine;
using System;

namespace ARHandyman.Tools
{
    /// <summary>
    /// Виртуальный лазерный уровень — проецирует лазерные линии
    /// вдоль трёх осей (X, Y, Z) от точки крепления на реальной поверхности.
    /// Использует LineRenderer для визуализации и SurfaceNormal
    /// для ортонормального базиса проекции.
    /// </summary>
    public class LaserLevelController : MonoBehaviour
    {
        [Header("Laser Settings")]
        [Tooltip("Длина луча в метрах")]
        [SerializeField] private float _laserLength = 10f;

        [Tooltip("Ширина линии лазера")]
        [SerializeField] private float _laserWidth = 0.003f;

        [Tooltip("Цвет горизонтального луча (ось X)")]
        [SerializeField] private Color _horizontalColor = new Color(0f, 1f, 0.2f, 0.9f);

        [Tooltip("Цвет вертикального луча (ось Y)")]
        [SerializeField] private Color _verticalColor = new Color(1f, 0.2f, 0.2f, 0.9f);

        [Tooltip("Цвет глубинного луча (ось Z)")]
        [SerializeField] private Color _depthColor = new Color(0.2f, 0.5f, 1f, 0.9f);

        [Header("References")]
        [SerializeField] private Transform _anchorPoint;

        // LineRenderers для трёх осей
        private LineRenderer _laserX;
        private LineRenderer _laserY;
        private LineRenderer _laserZ;

        // Состояние включения каждой оси
        private bool _axisXEnabled = true;
        private bool _axisYEnabled = true;
        private bool _axisZEnabled = false;

        // Orthonormal basis from surface normal
        private Vector3 _surfaceNormal = Vector3.up;
        private Vector3 _surfaceTangent;
        private Vector3 _surfaceBitangent;

        public event Action<bool, bool, bool> OnAxesChanged;

        private void Awake()
        {
            InitializeLineRenderers();
            ComputeOrthonormalBasis();
        }

        private void Start()
        {
            UpdateLaserVisuals();
        }

        private void InitializeLineRenderers()
        {
            _laserX = CreateLaser("Laser_X", _horizontalColor);
            _laserY = CreateLaser("Laser_Y", _verticalColor);
            _laserZ = CreateLaser("Laser_Z", _depthColor);
        }

        /// <summary>
        /// Создаёт LineRenderer для одного лазерного луча.
        /// </summary>
        private LineRenderer CreateLaser(string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);

            var lr = go.AddComponent<LineRenderer>();
            lr.startWidth = _laserWidth;
            lr.endWidth = _laserWidth;
            lr.material = new Material(Shader.Find("Unlit/Color"))
            {
                color = color
            };
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.enabled = false;

            return lr;
        }

        /// <summary>
        /// Вычисляет ортонормальный базис из нормали поверхности.
        /// Нормаль → Up, Cross(Normal, Forward_hint) → Right, Cross(Right, Normal) → Forward.
        /// </summary>
        private void ComputeOrthonormalBasis()
        {
            _surfaceNormal = _surfaceNormal.normalized;

            // Выбираем вспомогательный вектор, не коллинеарный нормали
            var hint = Mathf.Abs(Vector3.Dot(_surfaceNormal, Vector3.forward)) > 0.99f
                ? Vector3.right
                : Vector3.forward;

            _surfaceTangent = Vector3.Cross(_surfaceNormal, hint).normalized;
            _surfaceBitangent = Vector3.Cross(_surfaceTangent, _surfaceNormal).normalized;
        }

        /// <summary>
        /// Устанавливает точку крепления лазерного уровня.
        /// Вызывается при размещении на поверхности через Raycast.
        /// </summary>
        public void SetAnchorPoint(Vector3 position, Vector3 surfaceNormal)
        {
            if (_anchorPoint == null)
            {
                _anchorPoint = new GameObject("LaserAnchor").transform;
                _anchorPoint.SetParent(transform);
            }

            _anchorPoint.position = position;
            _surfaceNormal = surfaceNormal;

            ComputeOrthonormalBasis();
            UpdateLaserVisuals();
        }

        /// <summary>
        /// Переключает отображение оси X (горизонталь).
        /// </summary>
        public void ToggleAxisX()
        {
            _axisXEnabled = !_axisXEnabled;
            _laserX.enabled = _axisXEnabled;
            OnAxesChanged?.Invoke(_axisXEnabled, _axisYEnabled, _axisZEnabled);
        }

        /// <summary>
        /// Переключает отображение оси Y (вертикаль).
        /// </summary>
        public void ToggleAxisY()
        {
            _axisYEnabled = !_axisYEnabled;
            _laserY.enabled = _axisYEnabled;
            OnAxesChanged?.Invoke(_axisXEnabled, _axisYEnabled, _axisZEnabled);
        }

        /// <summary>
        /// Переключает отображение оси Z (глубина/перпендикуляр).
        /// </summary>
        public void ToggleAxisZ()
        {
            _axisZEnabled = !_axisZEnabled;
            _laserZ.enabled = _axisZEnabled;
            OnAxesChanged?.Invoke(_axisXEnabled, _axisYEnabled, _axisZEnabled);
        }

        /// <summary>
        /// Обновляет позиции всех лазерных линий.
        /// Вызывается каждый кадр или при перемещении якоря.
        /// </summary>
        public void UpdateLaserVisuals()
        {
            if (_anchorPoint == null) return;

            var origin = _anchorPoint.position;

            // Ось X — вдоль касательной поверхности (горизонталь)
            if (_axisXEnabled)
            {
                _laserX.SetPosition(0, origin - _surfaceTangent * _laserLength);
                _laserX.SetPosition(1, origin + _surfaceTangent * _laserLength);
            }

            // Ось Y — вдоль нормали поверхности (вертикаль/вверх)
            if (_axisYEnabled)
            {
                _laserY.SetPosition(0, origin - _surfaceNormal * _laserLength);
                _laserY.SetPosition(1, origin + _surfaceNormal * _laserLength);
            }

            // Ось Z — перпендикуляр (в глубину поверхности)
            if (_axisZEnabled)
            {
                _laserZ.SetPosition(0, origin - _surfaceBitangent * _laserLength);
                _laserZ.SetPosition(1, origin + _surfaceBitangent * _laserLength);
            }
        }

        /// <summary>
        /// Устанавливает длину всех лазерных лучей.
        /// </summary>
        public void SetLaserLength(float length)
        {
            _laserLength = Mathf.Clamp(length, 0.5f, 50f);
            UpdateLaserVisuals();
        }

        /// <summary>
        /// Включает/выключает все лазерные лучи.
        /// </summary>
        public void SetAllLasersActive(bool active)
        {
            _laserX.enabled = active && _axisXEnabled;
            _laserY.enabled = active && _axisYEnabled;
            _laserZ.enabled = active && _axisZEnabled;
        }

        private void OnDestroy()
        {
            if (_laserX != null && _laserX.material != null)
                Destroy(_laserX.material);
            if (_laserY != null && _laserY.material != null)
                Destroy(_laserY.material);
            if (_laserZ != null && _laserZ.material != null)
                Destroy(_laserZ.material);
        }
    }
}
