using UnityEngine;

/// <summary>
/// Projects three virtual laser lines along a detected surface.
/// Used for horizontal/vertical alignment during renovation work.
/// Requires: SceneMeshProvider, right controller input.
/// </summary>
[RequireComponent(typeof(SceneMeshProvider))]
public class LaserLevelController : MonoBehaviour
{
    [Header("Laser Settings")]
    [SerializeField, Range(0.001f, 0.01f), Tooltip("Width of laser lines in meters")]
    private float laserWidth = 0.003f;

    [SerializeField, Tooltip("Color of the projected laser lines")]
    private Color laserColor = new Color(0f, 1f, 0.4f, 0.9f);

    [SerializeField, Range(0.005f, 0.05f), Tooltip("Snap sensitivity to surface")]
    private float snapThreshold = 0.02f;

    [SerializeField, Tooltip("Maximum laser projection distance")]
    private float maxLaserLength = 50f;

    [Header("References")]
    [SerializeField, Tooltip("Layer mask for surface detection")]
    private LayerMask surfaceMask;

    private LineRenderer[] _laserLines = new LineRenderer[3];
    private SceneMeshProvider _meshProvider;
    private bool _isActive;
    private Vector3 _currentHitPoint;
    private Vector3 _currentNormal;
    private bool _hasSurface;

    public bool IsActive => _isActive;
    public bool HasSurface => _hasSurface;
    public Vector3 HitPoint => _currentHitPoint;
    public Vector3 SurfaceNormal => _currentNormal;

    // Laser line indices
    private const int LINE_HORIZONTAL = 0;
    private const int LINE_VERTICAL = 1;
    private const int LINE_PERPENDICULAR = 2;

    #region Unity Lifecycle

    private void Awake()
    {
        _meshProvider = GetComponent<SceneMeshProvider>();
        InitializeLaserLines();
    }

    private void Update()
    {
        if (!_isActive) return;
        ProjectLaserFromController();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Activates the laser level tool.
    /// </summary>
    public void Activate()
    {
        _isActive = true;
        SetLasersVisible(true);
        Debug.Log("[LaserLevel] Activated.");
    }

    /// <summary>
    /// Deactivates the laser level tool.
    /// </summary>
    public void Deactivate()
    {
        _isActive = false;
        _hasSurface = false;
        SetLasersVisible(false);
    }

    /// <summary>
    /// Sets the laser color (e.g., change for different modes).
    /// </summary>
    public void SetColor(Color color)
    {
        laserColor = color;
        foreach (var lr in _laserLines)
        {
            if (lr != null)
                lr.material.color = color;
        }
    }

    #endregion

    #region Private Methods

    private void InitializeLaserLines()
    {
        var shader = Shader.Find("Unlit/Color");
        var mat = new Material(shader) { color = laserColor };

        string[] names = { "LaserH", "LaserV", "LaserP" };
        for (int i = 0; i < 3; i++)
        {
            var go = new GameObject(names[i]);
            go.transform.SetParent(transform);
            _laserLines[i] = go.AddComponent<LineRenderer>();
            _laserLines[i].startWidth = laserWidth;
            _laserLines[i].endWidth = laserWidth;
            _laserLines[i].material = mat;
            _laserLines[i].positionCount = 2;
            _laserLines[i].enabled = false;
        }
    }

    private void ProjectLaserFromController()
    {
        // Get right controller position and forward direction
        Vector3 controllerPos = OVRInput.GetControllerPosition(OVRInput.Controller.RTouch);
        Quaternion controllerRot = OVRInput.GetLocalControllerRotation(OVRInput.Controller.RTouch);
        Vector3 forward = controllerRot * Vector3.forward;

        // Raycast against scene surfaces
        if (Physics.Raycast(controllerPos, forward, out RaycastHit hit, 20f, surfaceMask))
        {
            _currentHitPoint = hit.point;
            _currentNormal = hit.normal;
            _hasSurface = true;

            // Construct orthonormal basis on the surface
            Vector3 up = Vector3.up;
            Vector3 right = Vector3.Cross(_currentNormal, up).normalized;

            // Handle edge case: normal nearly parallel to up
            if (right.sqrMagnitude < 0.001f)
            {
                up = Vector3.right;
                right = Vector3.Cross(_currentNormal, up).normalized;
            }

            Vector3 correctedUp = Vector3.Cross(right, _currentNormal).normalized;

            // Horizontal line (along right axis on surface)
            _laserLines[LINE_HORIZONTAL].SetPosition(0, _currentHitPoint - right * maxLaserLength);
            _laserLines[LINE_HORIZONTAL].SetPosition(1, _currentHitPoint + right * maxLaserLength);

            // Vertical line (along correctedUp axis on surface)
            _laserLines[LINE_VERTICAL].SetPosition(0, _currentHitPoint - correctedUp * maxLaserLength);
            _laserLines[LINE_VERTICAL].SetPosition(1, _currentHitPoint + correctedUp * maxLaserLength);

            // Perpendicular line (along normal, for depth reference)
            _laserLines[LINE_PERPENDICULAR].SetPosition(0, _currentHitPoint - _currentNormal * 0.5f);
            _laserLines[LINE_PERPENDICULAR].SetPosition(1, _currentHitPoint + _currentNormal * maxLaserLength);

            SetLasersVisible(true);
        }
        else
        {
            _hasSurface = false;
            SetLasersVisible(false);
        }
    }

    private void SetLasersVisible(bool visible)
    {
        foreach (var lr in _laserLines)
        {
            if (lr != null) lr.enabled = visible;
        }
    }

    #endregion
}