using UnityEngine;
using System.Collections.Generic;

namespace ARHandyman.Tools
{
    /// <summary>
    /// Процедурная сетка плитки с настраиваемыми размерами плитки и швов.
    /// Генерирует единый Mesh для оптимизации (single draw call).
    /// Привязывается к Spatial Anchor для стабильного позиционирования.
    /// </summary>
    public class GridRenderer : MonoBehaviour
    {
        [Header("Tile Configuration")]
        [Tooltip("Ширина одной плитки (м)")]
        [SerializeField] private float _tileWidth = 0.3f;

        [Tooltip("Высота одной плитки (м)")]
        [SerializeField] private float _tileHeight = 0.3f;

        [Tooltip("Ширина шва между плитками (м)")]
        [SerializeField] private float _groutWidth = 0.005f;

        [Tooltip("Количество колонок сетки")]
        [SerializeField] private int _columns = 5;

        [Tooltip("Количество рядов сетки")]
        [SerializeField] private int _rows = 5;

        [Header("Visuals")]
        [Tooltip("Цвет шва")]
        [SerializeField] private Color _groutColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);

        [Tooltip("Цвет рамки")]
        [SerializeField] private Color _borderColor = new Color(0.2f, 0.8f, 1f, 0.8f);

        [Header("References")]
        [SerializeField] private Material _gridMaterial;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _gridMesh;

        // Cached values for rebuild detection
        private float _cachedTileWidth;
        private float _cachedTileHeight;
        private float _cachedGroutWidth;
        private int _cachedColumns;
        private int _cachedRows;

        public float TotalWidth => _columns * (_tileWidth + _groutWidth);
        public float TotalHeight => _rows * (_tileHeight + _groutWidth);

        public event System.Action OnGridRebuilt;

        private void Awake()
        {
            _meshFilter = gameObject.AddComponent<MeshFilter>();
            _meshRenderer = gameObject.AddComponent<MeshRenderer>();

            if (_gridMaterial != null)
                _meshRenderer.material = _gridMaterial;
            else
                _meshRenderer.material = CreateDefaultMaterial();

            CacheParams();
            RebuildMesh();
        }

        private Material CreateDefaultMaterial()
        {
            return new Material(Shader.Find("Unlit/Color"))
            {
                color = _groutColor
            };
        }

        /// <summary>
        /// Генерирует процедурный Mesh для всей сетки.
        /// Использует quad для каждой плитки, обеспечивая единый draw call.
        /// </summary>
        public void RebuildMesh()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();

            float cellW = _tileWidth + _groutWidth;
            float cellH = _tileHeight + _groutWidth;
            float halfW = TotalWidth * 0.5f;
            float halfH = TotalHeight * 0.5f;

            int vertexIndex = 0;

            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _columns; col++)
                {
                    // Центр ячейки
                    float cx = col * cellW - halfW + cellW * 0.5f;
                    float cy = row * cellH - halfH + cellH * 0.5f;

                    // Углы плитки
                    float hw = _tileWidth * 0.5f;
                    float hh = _tileHeight * 0.5f;

                    // 4 вершины одного quad
                    vertices.Add(new Vector3(cx - hw, cy - hh, 0)); // 0: bottom-left
                    vertices.Add(new Vector3(cx + hw, cy - hh, 0)); // 1: bottom-right
                    vertices.Add(new Vector3(cx + hw, cy + hh, 0)); // 2: top-right
                    vertices.Add(new Vector3(cx - hw, cy + hh, 0)); // 3: top-left

                    // UV координаты для каждой плитки (0..1)
                    uvs.Add(new Vector2(0, 0));
                    uvs.Add(new Vector2(1, 0));
                    uvs.Add(new Vector2(1, 1));
                    uvs.Add(new Vector2(0, 1));

                    // Цвет вершины (для визуализации швов)
                    for (int v = 0; v < 4; v++)
                        colors.Add(_groutColor);

                    // Два треугольника (CCW winding)
                    triangles.Add(vertexIndex + 0);
                    triangles.Add(vertexIndex + 2);
                    triangles.Add(vertexIndex + 1);
                    triangles.Add(vertexIndex + 0);
                    triangles.Add(vertexIndex + 3);
                    triangles.Add(vertexIndex + 2);

                    vertexIndex += 4;
                }
            }

            // Создаём или пересоздаём Mesh
            if (_gridMesh == null)
                _gridMesh = new Mesh { name = "TileGrid" };
            else
                _gridMesh.Clear();

            _gridMesh.SetVertices(vertices);
            _gridMesh.SetTriangles(triangles, 0);
            _gridMesh.SetUVs(0, uvs);
            _gridMesh.SetColors(colors);
            _gridMesh.RecalculateNormals();
            _gridMesh.RecalculateBounds();

            _meshFilter.mesh = _gridMesh;
            CacheParams();

            OnGridRebuilt?.Invoke();
        }

        /// <summary>
        /// Обновляет размер плитки и пересобирает сетку.
        /// </summary>
        public void SetTileSize(float width, float height)
        {
            _tileWidth = Mathf.Clamp(width, 0.01f, 2f);
            _tileHeight = Mathf.Clamp(height, 0.01f, 2f);
            RebuildMesh();
        }

        /// <summary>
        /// Обновляет ширину шва и пересобирает сетку.
        /// </summary>
        public void SetGroutWidth(float width)
        {
            _groutWidth = Mathf.Clamp(width, 0f, 0.05f);
            RebuildMesh();
        }

        /// <summary>
        /// Обновляет размер сетки (колонки x ряды).
        /// </summary>
        public void SetGridSize(int columns, int rows)
        {
            _columns = Mathf.Clamp(columns, 1, 50);
            _rows = Mathf.Clamp(rows, 1, 50);
            RebuildMesh();
        }

        /// <summary>
        /// Проверяет, нужно ли пересобрать Mesh при изменении параметров.
        /// </summary>
        public bool NeedsRebuild()
        {
            return _tileWidth != _cachedTileWidth
                || _tileHeight != _cachedTileHeight
                || _groutWidth != _cachedGroutWidth
                || _columns != _cachedColumns
                || _rows != _cachedRows;
        }

        private void CacheParams()
        {
            _cachedTileWidth = _tileWidth;
            _cachedTileHeight = _tileHeight;
            _cachedGroutWidth = _groutWidth;
            _cachedColumns = _columns;
            _cachedRows = _rows;
        }

        private void OnDestroy()
        {
            if (_gridMesh != null)
                Destroy(_gridMesh);
        }
    }
}
