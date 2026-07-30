using UnityEngine;

/// <summary>
/// Controls the Passthrough (Video See-Through) mode for AR-Handyman.
/// Configures brightness, overlay opacity, and boundary visibility.
/// Attach to the OVRCameraRig or a dedicated Passthrough manager object.
/// </summary>
[RequireComponent(typeof(OVRManager))]
public class PassthroughController : MonoBehaviour
{
    [Header("Passthrough Configuration")]
    [SerializeField, Range(0f, 1f), Tooltip("Brightness of the Passthrough feed")]
    private float passthroughBrightness = 1.0f;

    [SerializeField, Range(0f, 1f), Tooltip("Opacity of holographic overlays")]
    private float overlayOpacity = 0.85f;

    [SerializeField, Tooltip("Show the Quest guardian boundary")]
    private bool showBoundary = false;

    private OVRPassthroughLayer _passthroughLayer;
    private bool _isPassthroughActive;

    public bool IsPassthroughActive => _isPassthroughActive;
    public float OverlayOpacity
    {
        get => overlayOpacity;
        set
        {
            overlayOpacity = Mathf.Clamp01(value);
            UpdateOverlaySettings();
        }
    }

    #region Unity Lifecycle

    private void Start()
    {
        InitializePassthrough();
    }

    private void OnDestroy()
    {
        DisablePassthrough();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Enables Passthrough mode with the configured brightness.
    /// </summary>
    public void EnablePassthrough()
    {
        if (_isPassthroughActive) return;

        if (_passthroughLayer == null)
            InitializePassthrough();

        OVRManager.instance.isInsightPassthroughEnabled = true;
        _isPassthroughActive = true;

        Debug.Log("[PassthroughController] Passthrough enabled.");
    }

    /// <summary>
    /// Disables Passthrough and returns to VR opaque mode.
    /// </summary>
    public void DisablePassthrough()
    {
        if (!_isPassthroughActive) return;

        OVRManager.instance.isInsightPassthroughEnabled = false;
        _isPassthroughActive = false;

        Debug.Log("[PassthroughController] Passthrough disabled.");
    }

    /// <summary>
    /// Toggles Passthrough on/off.
    /// </summary>
    public void TogglePassthrough()
    {
        if (_isPassthroughActive)
            DisablePassthrough();
        else
            EnablePassthrough();
    }

    /// <summary>
    /// Sets the Passthrough brightness (0-1 range).
    /// </summary>
    public void SetBrightness(float brightness)
    {
        passthroughBrightness = Mathf.Clamp01(brightness);
        if (_passthroughLayer != null)
        {
            // Adjust the Passthrough layer color scale for brightness control
            var colorScale = new Color(
                passthroughBrightness,
                passthroughBrightness,
                passthroughBrightness,
                overlayOpacity);
            _passthroughLayer.colorScaleEditor = colorScale;
        }
    }

    #endregion

    #region Private Methods

    private void InitializePassthrough()
    {
        // Create and configure the Passthrough layer
        var go = new GameObject("PassthroughLayer");
        go.transform.SetParent(transform);
        _passthroughLayer = go.AddComponent<OVRPassthroughLayer>();
        _passthroughLayer.overlayType = OVROverlay.OverlayType.OverlayUnderlay;
        _passthroughLayer.hidden = false;

        // Set initial brightness and opacity
        SetBrightness(passthroughBrightness);

        // Configure boundary visibility
        OVRManager.instance.boundaryGeometryVisible = showBoundary;

        // Enable Passthrough
        EnablePassthrough();
    }

    private void UpdateOverlaySettings()
    {
        SetBrightness(passthroughBrightness);
    }

    #endregion
}
