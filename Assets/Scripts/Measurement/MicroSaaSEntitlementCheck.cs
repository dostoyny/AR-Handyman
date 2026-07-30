using UnityEngine;
using System.Collections;
using UnityEngine.Networking;

/// <summary>
/// Validates the user's Micro-SaaS subscription entitlement.
/// Checks against a server-side endpoint and fires events on status change.
/// Attach to the bootstrap GameManager object.
/// </summary>
public class MicroSaaSEntitlementCheck : MonoBehaviour
{
    private const string VALIDATE_URL = "https://api.ar-handyman.com/v1/entitlement/check";
    private const string APP_ID = "com.arhandyman.app";

    [Header("Timing")]
    [SerializeField, Tooltip("Seconds between validation checks")]
    private float checkInterval = 3600f;

    [SerializeField, Tooltip("Retry delay after failed check (seconds)")]
    private float retryDelay = 60f;

    [Header("State")]
    public bool IsProUser { get; private set; }
    public System.DateTime Expiration { get; private set; }
    public bool IsChecking { get; private set; }

    [Header("Events")]
    public event System.Action<bool> OnSubscriptionChanged;
    public event System.Action<string> OnValidationError;

    private float _checkTimer;

    #region Unity Lifecycle

    private void Start()
    {
        StartCoroutine(RunValidation());
    }

    private void Update()
    {
        if (IsChecking) return;

        _checkTimer += Time.deltaTime;
        if (_checkTimer >= checkInterval)
        {
            _checkTimer = 0f;
            StartCoroutine(RunValidation());
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Forces an immediate validation check.
    /// </summary>
    public void ForceCheck()
    {
        StopAllCoroutines();
        StartCoroutine(RunValidation());
    }

    /// <summary>
    /// Sets the subscription state manually (for testing).
    /// </summary>
    public void SetProForTesting(bool isPro, System.DateTime? expiry = null)
    {
        bool wasPro = IsProUser;
        IsProUser = isPro;
        Expiration = expiry ?? System.DateTime.MaxValue;

        if (wasPro != IsProUser)
            OnSubscriptionChanged?.Invoke(IsProUser);
    }

    #endregion

    #region Private Methods

    private IEnumerator RunValidation()
    {
        IsChecking = true;

        string userId = GetUserId();

        using var request = new UnityWebRequest(VALIDATE_URL, "POST");

        var payload = new EntitlementPayload { app_id = APP_ID, user_id = userId };
        string jsonPayload = JsonUtility.ToJson(payload);

        request.SetRequestHeader("Content-Type", "application/json");
        request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(jsonPayload));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = 10;

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            ProcessResponse(request.downloadHandler.text);
        }
        else
        {
            Debug.LogWarning($"[Entitlement] Validation failed: {request.error}");
            OnValidationError?.Invoke(request.error);

            // Retry sooner on failure
            _checkTimer = checkInterval - retryDelay;
        }

        IsChecking = false;
    }

    private void ProcessResponse(string json)
    {
        try
        {
            var response = JsonUtility.FromJson<EntitlementResponse>(json);
            bool wasPro = IsProUser;

            IsProUser = response.is_active && response.expires_at > System.DateTime.UtcNow;
            Expiration = response.expires_at;

            Debug.Log($"[Entitlement] Pro={IsProUser}, Expires={Expiration}");

            if (wasPro != IsProUser)
                OnSubscriptionChanged?.Invoke(IsProUser);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Entitlement] Parse error: {e.Message}");
            OnValidationError?.Invoke(e.Message);
        }
    }

    private string GetUserId()
    {
        // Use Meta platform user ID if available, fallback for editor testing
        if (OVRPlatform.initialized && OVRPlatform.UserID != 0)
            return OVRPlatform.UserID.ToString();

#if UNITY_EDITOR
        return "editor_test_user";
#else
        return "unknown_user";
#endif
    }

    #endregion

    #region Data Classes

    [System.Serializable]
    private class EntitlementPayload
    {
        public string app_id;
        public string user_id;
    }

    [System.Serializable]
    private class EntitlementResponse
    {
        public bool is_active;
        public string expires_at;
        public System.DateTime expires_at_parsed;
    }

    #endregion
}
