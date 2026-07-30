using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Text;
using System.Threading.Tasks;

namespace ARHandyman.Services
{
    /// <summary>
    /// Проверка подписки Micro-SaaS через Meta Platform Billing API.
    /// Верифицирует право доступа ($5/мес) на сервере Meta
    /// перед активацией функционала приложения.
    /// </summary>
    public class MicroSaaSEntitlementCheck : MonoBehaviour
    {
        [Header("Billing Configuration")]
        [Tooltip("Product SKU из Meta Developer Dashboard")]
        [SerializeField] private string _productSku = "ar_handyman_pro_monthly";

        [Tooltip("URL эндпоинта проверки прав доступа")]
        [SerializeField] private string _entitlementEndpoint = "https://graph.oculus.com/user/entitlements";

        [Tooltip("Таймаут запроса в секундах")]
        [SerializeField] private float _requestTimeout = 10f;

        [Header("State")]
        [SerializeField] private bool _isSubscribed;
        [SerializeField] private bool _isChecking;
        [SerializeField] private string _lastError;

        public bool IsSubscribed => _isSubscribed;
        public bool IsChecking => _isChecking;
        public string LastError => _lastError;

        public event Action<bool> OnSubscriptionStatusChanged;
        public event Action<string> OnEntitlementError;
        public event Action OnCheckCompleted;

        /// <summary>
        /// Запускает асинхронную проверку подписки.
        /// Результат приходит через события OnSubscriptionStatusChanged / OnEntitlementError.
        /// </summary>
        public async Task CheckEntitlementAsync()
        {
            if (_isChecking)
            {
                Debug.LogWarning("[MicroSaaS] Check already in progress.");
                return;
            }

            _isChecking = true;
            _lastError = null;

            try
            {
                var accessToken = await GetAccessTokenAsync();
                if (string.IsNullOrEmpty(accessToken))
                {
                    SetError("Failed to retrieve access token.");
                    return;
                }

                var request = CreateEntitlementRequest(accessToken);
                var operation = request.SendWebRequest();

                while (!operation.isDone)
                    await Task.Yield();

                ProcessResponse(request);
            }
            catch (Exception ex)
            {
                SetError($"Entitlement check failed: {ex.Message}");
            }
            finally
            {
                _isChecking = false;
                OnCheckCompleted?.Invoke();
            }
        }

        /// <summary>
        /// Получает OAuth access token пользователя через Meta XR SDK.
        /// </summary>
        private async Task<string> GetAccessTokenAsync()
        {
            // В реальной реализации используется OVR.Platform
            // для получения токена текущего пользователя
            var tcs = new TaskCompletionSource<string>();

            // Проверяем, есть ли пользователь в системе
            if (!OVR.Users.IsInitialized)
            {
                OVR.Users.Initialize();
            }

            // Получаем токен через Meta Platform API
            await Task.Delay(100); // Simulated async for SDK callback

            var user = OVR.Users.GetLoggedInUser();
            if (user != null && user.OculusID != null)
            {
                return user.AccessToken;
            }

            Debug.LogWarning("[MicroSaaS] No logged-in user found.");
            return null;
        }

        /// <summary>
        /// Создаёт HTTP-запрос для проверки прав доступа.
        /// </summary>
        private UnityWebRequest CreateEntitlementRequest(string accessToken)
        {
            var url = $"{_entitlementEndpoint}?access_token={accessToken}&sku={_productSku}";
            var request = UnityWebRequest.Get(url);
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = (int)_requestTimeout;
            return request;
        }

        /// <summary>
        /// Обрабатывает ответ сервера и обновляет состояние подписки.
        /// </summary>
        private void ProcessResponse(UnityWebRequest request)
        {
            if (request.result == UnityWebRequest.Result.ConnectionError
                || request.result == UnityWebRequest.Result.ProtocolError)
            {
                SetError($"HTTP Error: {request.error} (Code: {request.responseCode})");
                return;
            }

            try
            {
                var responseJson = request.downloadHandler.text;
                var wasSubscribed = _isSubscribed;

                // Парсим JSON-ответ (упрощённо, в продакшене использовать JsonUtility)
                var response = JsonUtility.FromJson<EntitlementResponse>(responseJson);

                if (response != null && response.is_entitled)
                {
                    _isSubscribed = true;
                    Debug.Log($"[MicroSaaS] Subscription active. SKU: {_productSku}");
                }
                else
                {
                    _isSubscribed = false;
                    Debug.Log("[MicroSaaS] No active subscription found.");
                }

                if (wasSubscribed != _isSubscribed)
                    OnSubscriptionStatusChanged?.Invoke(_isSubscribed);
            }
            catch (Exception ex)
            {
                SetError($"Failed to parse entitlement response: {ex.Message}");
            }
        }

        /// <summary>
        /// Обновляет состояние ошибки и вызывает событие.
        /// </summary>
        private void SetError(string error)
        {
            _lastError = error;
            Debug.LogError($"[MicroSaaS] {error}");
            OnEntitlementError?.Invoke(error);
        }

        /// <summary>
        /// Запускает проверку при запуске сцены.
        /// </summary>
        private async void Start()
        {
            await CheckEntitlementAsync();
        }

        // Структура для десериализации ответа Meta API
        [Serializable]
        public class EntitlementResponse
        {
            public bool is_entitled;
            public string sku;
            public long expires_at;
        }
    }
}
