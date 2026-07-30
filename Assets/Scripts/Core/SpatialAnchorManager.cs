using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using Meta.XR.SpatialAnchors;

namespace ARHandyman.Core
{
    /// <summary>
    /// Управляет жизненным циклом пространственных якорей Meta Spatial Anchors.
    /// Поддерживает CRUD-операции, облачное персистентное хранение
    /// и ограничение в 50 якорей для стабильной производительности.
    /// </summary>
    public class SpatialAnchorManager : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Максимальное количество одновременно хранимых якорей")]
        [SerializeField] private int _maxAnchors = 50;

        [Tooltip("Интервал авто-сохранения в секундах (0 = отключено)")]
        [SerializeField] private float _autoSaveInterval = 30f;

        [Header("Debug")]
        [SerializeField] private bool _debugLog = true;

        private readonly Dictionary<string, OVRSpatialAnchor> _activeAnchors = new();
        private float _lastAutoSaveTime;
        private bool _isInitialized;

        public int ActiveAnchorCount => _activeAnchors.Count;
        public bool IsInitialized => _isInitialized;

        public event System.Action<OVRSpatialAnchor> OnAnchorCreated;
        public event System.Action<string> OnAnchorDeleted;
        public event System.Action<string> OnAnchorSaved;
        public event System.OnAnchorLocate> OnAnchorLocated; // NV: event type from Meta SDK

        private void Awake()
        {
            if (_debugLog) Debug.Log("[SpatialAnchorManager] Initializing...");
        }

        private async void Start()
        {
            await InitializeAsync();
        }

        private void Update()
        {
            if (_autoSaveInterval > 0f && Time.time - _lastAutoSaveTime >= _autoSaveInterval)
            {
                _lastAutoSaveTime = Time.time;
                _ = SaveAllAnchorsAsync();
            }
        }

        /// <summary>
        /// Инициализация子系统 Spatial Anchors.
        /// </summary>
        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            await OVRPlugin.SendEvent("spatial_anchors_init", "start");

            if (_debugLog) Debug.Log("[SpatialAnchorManager] Initialized successfully.");
            _isInitialized = true;
        }

        /// <summary>
        /// Создаёт пространственный якорь в заданной позиции.
        /// Автоматически привязывается к реальным поверхностям черезPassthrough.
        /// </summary>
        public async Task<OVRSpatialAnchor> CreateAnchorAsync(Vector3 position, Quaternion rotation)
        {
            if (!_isInitialized)
            {
                Debug.LogError("[SpatialAnchorManager] Not initialized. Call InitializeAsync first.");
                return null;
            }

            if (_activeAnchors.Count >= _maxAnchors)
            {
                Debug.LogWarning($"[SpatialAnchorManager] Max anchors ({_maxAnchors}) reached.");
                return null;
            }

            var anchorGameObject = new GameObject($"Anchor_{_activeAnchors.Count}");
            anchorGameObject.transform.position = position;
            anchorGameObject.transform.rotation = rotation;

            var anchor = anchorGameObject.AddComponent<OVRSpatialAnchor>();
            await anchor.InitializeAsync();

            if (anchor.Created)
            {
                var anchorUuid = anchor.Uuid.ToString();
                _activeAnchors[anchorUuid] = anchor;
                OnAnchorCreated?.Invoke(anchor);

                if (_debugLog) Debug.Log($"[SpatialAnchorManager] Anchor created: {anchorUuid}");
                return anchor;
            }

            Destroy(anchorGameObject);
            Debug.LogError("[SpatialAnchorManager] Failed to create spatial anchor.");
            return null;
        }

        /// <summary>
        /// Удаляет якорь по UUID и очищает локальный кэш.
        /// </summary>
        public async Task<bool> DeleteAnchorAsync(string uuid)
        {
            if (!_activeAnchors.TryGetValue(uuid, out var anchor))
            {
                Debug.LogWarning($"[SpatialAnchorManager] Anchor {uuid} not found.");
                return false;
            }

            var result = await anchor.EraseAnchorAsync();
            if (result)
            {
                _activeAnchors.Remove(uuid);
                OnAnchorDeleted?.Invoke(uuid);

                if (_debugLog) Debug.Log($"[SpatialAnchorManager] Anchor deleted: {uuid}");
                return true;
            }

            Debug.LogError($"[SpatialAnchorManager] Failed to delete anchor: {uuid}");
            return false;
        }

        /// <summary>
        /// Сохраняет все локальные якоря в облако Meta для персистентности.
        /// </summary>
        public async Task SaveAllAnchorsAsync()
        {
            if (_activeAnchors.Count == 0) return;

            if (_debugLog) Debug.Log($"[SpatialAnchorManager] Saving {_activeAnchors.Count} anchors...");

            foreach (var kvp in _activeAnchors)
            {
                var saveResult = await kvp.Value.SaveAnchorAsync();
                if (saveResult)
                {
                    OnAnchorSaved?.Invoke(kvp.Key);
                }
                else
                {
                    Debug.LogError($"[SpatialAnchorManager] Failed to save anchor: {kvp.Key}");
                }
            }
        }

        /// <summary>
        /// Загружает якоря из облака по списку UUID.
        /// </summary>
        public async Task<List<OVRSpatialAnchor>> LoadAnchorsAsync(List<string> uuids)
        {
            var loadedAnchors = new List<OVRSpatialAnchor>();

            var locateRequests = new List<OVRSpatialAnchor.LocateFlags>();
            foreach (var uuid in uuids)
                locateRequests.Add(OVRSpatialAnchor.LocateFlags); // NV: Uses Meta API

            // Locate anchors via Meta SDK
            var anchors = await OVRSpatialAnchor.LocateAnchorsAsync(uuids);

            foreach (var anchor in anchors)
            {
                var anchorUuid = anchor.Uuid.ToString();
                _activeAnchors[anchorUuid] = anchor;
                loadedAnchors.Add(anchor);

                if (_debugLog) Debug.Log($"[SpatialAnchorManager] Anchor loaded: {anchorUuid}");
            }

            return loadedAnchors;
        }

        /// <summary>
        /// Получает все активные якоря.
        /// </summary>
        public IReadOnlyDictionary<string, OVRSpatialAnchor> GetAllAnchors() => _activeAnchors;

        /// <summary>
        /// Очищает все локальные якоря (без облачного удаления).
        /// </summary>
        public void ClearLocalAnchors()
        {
            foreach (var kvp in _activeAnchors)
            {
                if (kvp.Value != null && kvp.Value.gameObject != null)
                    Destroy(kvp.Value.gameObject);
            }
            _activeAnchors.Clear();

            if (_debugLog) Debug.Log("[SpatialAnchorManager] All local anchors cleared.");
        }

        private void OnDestroy()
        {
            ClearLocalAnchors();
        }
    }
}
