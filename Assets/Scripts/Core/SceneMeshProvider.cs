using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Provides access to Meta Scene Understanding mesh data.
/// Caches mesh queries and exposes raycast/snap utilities
/// for measurement and alignment tools.
/// </summary>
public class SceneMeshProvider : MonoBehaviour
{
    [Header("Scene Mesh Settings")]
    [SerializeField, Tooltip("Maximum number of simultaneous mesh queries")]
    private int maxQueriesPerFrame = 3;

    [SerializeField, Layer]
    private int spatialMeshLayer = 10;

    [SerializeField, Tooltip("Downsample factor for visualization (1=full, 2=half)")]
    private int visualizationDownsample = 2;

    private OVRSemanticClassification _semanticClassification;
    private List<OVRSceneAnchor> _roomAnchors = new();
    private bool _isInitialized;

    public bool IsInitialized => _isInitialized;
    public LayerMask SpatialMeshMask => 1 << spatialMeshLayer;

    #region Unity Lifecycle

    private void Start()
    {
        InitializeSceneUnderstanding();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Performs a raycast against scene meshes and returns the hit info.
    /// </summary>
    public bool RaycastSurface(Ray ray, out RaycastHit hit, float maxDistance = 20f)
    {
        return Physics.Raycast(ray, out hit, maxDistance, SpatialMeshMask);
    }

    /// <summary>
    /// Overload: raycast from a point in a direction.
    /// </summary>
    public bool RaycastSurface(Vector3 origin, Vector3 direction, out RaycastHit hit, float maxDistance = 20f)
    {
        return Physics.Raycast(origin, direction, out hit, maxDistance, SpatialMeshMask);
    }

    /// <summary>
    /// Returns the surface normal at the hit point.
    /// </summary>
    public Vector3 GetSurfaceNormal(RaycastHit hit)
    {
        return hit.normal;
    }

    /// <summary>
    /// Gets the semantic label of the hit surface (wall, floor, ceiling, etc.).
    /// </summary>
    public string GetSemanticLabel(RaycastHit hit)
    {
        if (hit.collider == null) return "Unknown";

        var semantic = hit.collider.GetComponent<OVRSemanticClassification>();
        if (semantic == null) return "Unclassified";

        // Check common labels
        if (semantic.Contains(OVRSceneManager.Classification.Floor)) return "Floor";
        if (semantic.Contains(OVRSceneManager.Classification.WallFace)) return "Wall";
        if (semantic.Contains(OVRSceneManager.Classification.Ceiling)) return "Ceiling";
        if (semantic.Contains(OVRSceneManager.Classification.Table)) return "Table";
        if (semantic.Contains(OVRSceneManager.Classification.Couch)) return "Couch";
        if (semantic.Contains(OVRSceneManager.Classification.DoorFrame)) return "Door";
        if (semantic.Contains(OVRSceneManager.Classification.WindowFrame)) return "Window";

        return "Other";
    }

    /// <summary>
    /// Finds the best fit plane (largest surface) near the given point.
    /// Used for grid alignment and tile placement.
    /// </summary>
    public Plane? FindNearestPlane(Vector3 position, float searchRadius = 0.5f)
    {
        var hits = Physics.SphereCastAll(position, searchRadius, Vector3.down, 0.01f, SpatialMeshMask);
        if (hits.Length == 0) return null;

        // Return the plane of the closest hit
        var best = hits[0];
        foreach (var h in hits)
        {
            if (h.distance < best.distance) best = h;
        }

        return new Plane(best.normal, best.point);
    }

    /// <summary>
    /// Snaps a position to the nearest surface within the threshold.
    /// </summary>
    public bool SnapToSurface(Vector3 position, float threshold, out Vector3 snapped, out Vector3 normal)
    {
        if (Physics.Raycast(position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, threshold + 0.2f, SpatialMeshMask))
        {
            if (hit.distance <= threshold + 0.1f)
            {
                snapped = hit.point;
                normal = hit.normal;
                return true;
            }
        }
        snapped = position;
        normal = Vector3.up;
        return false;
    }

    #endregion

    #region Private Methods

    private void InitializeSceneUnderstanding()
    {
        // Request scene data from Meta Scene API
        var sceneManager = FindObjectOfType<OVRSceneManager>();
        if (sceneManager != null)
        {
            sceneManager.SceneModelLoaded += OnSceneModelLoaded;
        }
        else
        {
            Debug.LogWarning("[SceneMeshProvider] OVRSceneManager not found. Add it to the scene for mesh data.");
        }
    }

    private void OnSceneModelLoaded()
    {
        _isInitialized = true;
        Debug.Log("[SceneMeshProvider] Scene model loaded.");
    }

    #endregion
}
