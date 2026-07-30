using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Precision point-to-point spatial ruler.
/// Measures distances and angles between two 3D points.
/// Maintains a history of measurements for the session.
/// </summary>
public class SpatialRuler : MonoBehaviour
{
    [Header("Ruler Settings")]
    [SerializeField, Tooltip("Max measurement distance for free tier (meters)")]
    private float freeTierMaxDistance = 3f;

    [SerializeField, Tooltip("Max measurements stored in free tier")]
    private int freeTierMaxHistory = 5;

    [Header("Visual")]
    [SerializeField] private Material lineMaterial;
    [SerializeField] private GameObject endpointPrefab;
    [SerializeField, Range(0.001f, 0.005f)]
    private float lineWidth = 0.002f;

    [Header("State")]
    public bool isProUser;

    private LineRenderer _rulerLine;
    private GameObject _pointA;
    private GameObject _pointB;
    private bool _hasPointA;
    private Vector3 _pointAPosition;

    private readonly List<MeasurementRecord> _history = new();
    private const int MAX_PRO_HISTORY = 1000;

    public MeasurementRecord LastMeasurement { get; private set; }
    public IReadOnlyList<MeasurementRecord> History => _history.AsReadOnly();

    public struct MeasurementRecord
    {
        public Vector3 pointA, pointB;
        public float distance;
        public float angleDegrees;
        public System.DateTime timestamp;

        public override string ToString() =>
            $"{distance:F3}m | Angle: {angleDegrees:F1} deg | {timestamp:HH:mm:ss}";
    }

    #region Unity Lifecycle

    private void Start()
    {
        InitializeRulerLine();
    }

    private void Update()
    {
        UpdateLivePreview();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Places or confirms the first measurement point.
    /// </summary>
    public void PlacePointA(Vector3 position)
    {
        _pointAPosition = position;
        _hasPointA = true;

        if (_pointA == null)
            _pointA = Instantiate(endpointPrefab, position, Quaternion.identity, transform);
        else
            _pointA.transform.position = position;

        Debug.Log($"[SpatialRuler] Point A set at {position}");
    }

    /// <summary>
    /// Places the second point and finalizes the measurement.
    /// </summary>
    public MeasurementRecord PlacePointB(Vector3 position)
    {
        if (!_hasPointA)
        {
            Debug.LogWarning("[SpatialRuler] Place Point A first.");
            return default;
        }

        // Check free tier distance limit
        float rawDist = Vector3.Distance(_pointAPosition, position);
        if (!isProUser && rawDist > freeTierMaxDistance)
        {
            Debug.LogWarning($"[SpatialRuler] Distance {rawDist:F2}m exceeds free tier limit ({freeTierMaxDistance}m). Upgrade to Pro.");
            return default;
        }

        // Create point B marker
        if (_pointB == null)
            _pointB = Instantiate(endpointPrefab, position, Quaternion.identity, transform);
        else
            _pointB.transform.position = position;

        // Calculate measurement
        float distance = rawDist;
        float angle = Vector3.Angle(Vector3.up, (position - _pointAPosition).normalized);

        var record = new MeasurementRecord
        {
            pointA = _pointAPosition,
            pointB = position,
            distance = distance,
            angleDegrees = angle,
            timestamp = System.DateTime.Now
        };

        LastMeasurement = record;
        AddToHistory(record);
        UpdateRulerLine(_pointAPosition, position);

        Debug.Log($"[SpatialRuler] Measurement: {record}");
        return record;
    }

    /// <summary>
    /// Resets the ruler, clearing both points.
    /// </summary>
    public void Reset()
    {
        _hasPointA = false;
        _pointAPosition = Vector3.zero;
        LastMeasurement = default;

        if (_rulerLine != null) _rulerLine.enabled = false;
        if (_pointA != null) Destroy(_pointA);
        if (_pointB != null) Destroy(_pointB);
        _pointA = null;
        _pointB = null;
    }

    /// <summary>
    /// Clears the measurement history.
    /// </summary>
    public void ClearHistory()
    {
        _history.Clear();
    }

    #endregion

    #region Private Methods

    private void InitializeRulerLine()
    {
        var go = new GameObject("RulerLine");
        go.transform.SetParent(transform);
        _rulerLine = go.AddComponent<LineRenderer>();
        _rulerLine.startWidth = lineWidth;
        _rulerLine.endWidth = lineWidth;
        _rulerLine.material = lineMaterial;
        _rulerLine.positionCount = 2;
        _rulerLine.enabled = false;
    }

    private void UpdateRulerLine(Vector3 a, Vector3 b)
    {
        _rulerLine.SetPosition(0, a);
        _rulerLine.SetPosition(1, b);
        _rulerLine.enabled = true;
    }

    private void UpdateLivePreview()
    {
        if (!_hasPointA) return;

        // Show live preview line from point A to controller
        Vector3 controllerPos = OVRInput.GetControllerPosition(OVRInput.Controller.RTouch);
        UpdateRulerLine(_pointAPosition, controllerPos);
    }

    private void AddToHistory(MeasurementRecord record)
    {
        int maxHist = isProUser ? MAX_PRO_HISTORY : freeTierMaxHistory;

        _history.Add(record);

        // Enforce history limit
        while (_history.Count > maxHist)
            _history.RemoveAt(0);
    }

    #endregion
}