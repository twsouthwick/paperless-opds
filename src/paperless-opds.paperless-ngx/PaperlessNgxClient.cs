using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace PaperlessNgx;

/// <summary>
/// Client for interacting with Paperless-ngx's REST API.
/// </summary>
public sealed class PaperlessNgxClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly ILogger _logger;
    private readonly bool _ownsHttpClient;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Creates a new Paperless-ngx client.
    /// </summary>
    /// <param name="baseUrl">The base URL of the Paperless-ngx instance (e.g., http://localhost:8123)</param>
    /// <param name="logger">Logger instance</param>
    public PaperlessNgxClient(string baseUrl, ILogger logger)
        : this(new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) }, logger, ownsHttpClient: true)
    {
    }

    /// <summary>
    /// Creates a new Paperless-ngx client with a pre-configured HttpClient.
    /// </summary>
    /// <param name="httpClient">The HttpClient to use</param>
    /// <param name="logger">Logger instance</param>
    /// <param name="ownsHttpClient">Whether this client owns and should dispose the HttpClient</param>
    public PaperlessNgxClient(HttpClient httpClient, ILogger logger, bool ownsHttpClient = false)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _ownsHttpClient = ownsHttpClient;
    }

    /// <summary>
    /// Gets the base URL of the Paperless-ngx instance.
    /// </summary>
    public string BaseUrl => _httpClient.BaseAddress?.ToString() ?? "";

    /// <summary>
    /// Checks the onboarding status of Paperless-ngx.
    /// </summary>
    /// <returns>List of onboarding steps with their completion status</returns>
    public async Task<List<OnboardingStep>> GetOnboardingStatusAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync("/api/onboarding", cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var steps = await response.Content.ReadFromJsonAsync<List<OnboardingStep>>(JsonOptions, cancellationToken);
        return steps ?? [];
    }

    /// <summary>
    /// Waits for Paperless-ngx to be ready and returns the onboarding status.
    /// </summary>
    /// <param name="maxRetries">Maximum number of retries</param>
    /// <param name="delay">Delay between retries</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of onboarding steps (empty list if onboarding is already complete)</returns>
    public async Task<List<OnboardingStep>> WaitForReadyAsync(
        int maxRetries = 60,
        TimeSpan? delay = null,
        CancellationToken cancellationToken = default)
    {
        delay ??= TimeSpan.FromSeconds(2);

        for (var i = 0; i < maxRetries; i++)
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/onboarding", cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    var steps = await response.Content.ReadFromJsonAsync<List<OnboardingStep>>(JsonOptions, cancellationToken);
                    return steps ?? [];
                }

                // 5xx means HA is still starting up - retry
                if ((int)response.StatusCode >= 500)
                {
                    _logger.LogDebug("Paperless-ngx not ready yet (HTTP {StatusCode}), retrying...", response.StatusCode);
                    await Task.Delay(delay.Value, cancellationToken);
                    continue;
                }

                // Any other status (401, 403, 404, etc.) means HA is running but onboarding is complete/unavailable
                _logger.LogDebug("Paperless-ngx onboarding endpoint returned {StatusCode}, assuming onboarding is complete", response.StatusCode);
                return [new OnboardingStep { Step = "user", Done = true }];
            }
            catch (HttpRequestException ex)
            {
                _logger.LogDebug("Paperless-ngx not ready yet ({Message}), retrying...", ex.Message);
                await Task.Delay(delay.Value, cancellationToken);
            }
        }

        throw new TimeoutException("Paperless-ngx did not become ready within the expected time");
    }

    /// <summary>
    /// Creates the owner user during onboarding.
    /// </summary>
    /// <param name="username">The username for the owner</param>
    /// <param name="password">The password for the owner</param>
    /// <param name="name">The display name (defaults to username)</param>
    /// <param name="language">The language code (defaults to "en")</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The auth code for token exchange</returns>
    public async Task<string> CreateOwnerUserAsync(
        string username,
        string password,
        string? name = null,
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating owner user '{Username}'...", username);

        var request = new CreateUserRequest
        {
            ClientId = BaseUrl,
            Name = name ?? username,
            Username = username,
            Password = password,
            Language = language
        };

        var response = await _httpClient.PostAsJsonAsync("/api/onboarding/users", request, JsonOptions, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CreateUserResponse>(JsonOptions, cancellationToken);

        return result?.AuthCode ?? throw new InvalidOperationException("No auth code returned from user creation");
    }

    /// <summary>
    /// Exchanges an auth code for access and refresh tokens.
    /// </summary>
    /// <param name="authCode">The auth code from user creation</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Token response containing access and refresh tokens</returns>
    public async Task<TokenResponse> ExchangeAuthCodeAsync(
        string authCode,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Exchanging auth code for tokens...");

        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = authCode,
            ["client_id"] = BaseUrl
        });

        var response = await _httpClient.PostAsync("/auth/token", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions, cancellationToken);

        return tokens ?? throw new InvalidOperationException("No tokens returned from auth code exchange");
    }

    /// <summary>
    /// Completes the core config onboarding step.
    /// </summary>
    public async Task CompleteCoreConfigAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Completing core config step...");
        SetAuthorizationHeader(accessToken);
        
        var response = await _httpClient.PostAsync("/api/onboarding/core_config", null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Completes the integration onboarding step.
    /// </summary>
    public async Task CompleteIntegrationAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Completing integration step...");
        SetAuthorizationHeader(accessToken);

        var request = new IntegrationRequest
        {
            ClientId = BaseUrl,
            RedirectUri = BaseUrl
        };

        var response = await _httpClient.PostAsJsonAsync("/api/onboarding/integration", request, JsonOptions, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Completes the analytics onboarding step.
    /// </summary>
    public async Task CompleteAnalyticsAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Completing analytics step...");
        SetAuthorizationHeader(accessToken);
        
        var response = await _httpClient.PostAsync("/api/onboarding/analytics", null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Completes all remaining onboarding steps.
    /// </summary>
    public async Task CompleteOnboardingAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        await CompleteCoreConfigAsync(accessToken, cancellationToken);
        await CompleteIntegrationAsync(accessToken, cancellationToken);
        await CompleteAnalyticsAsync(accessToken, cancellationToken);
    }

    /// <summary>
    /// Generates a long-lived access token via WebSocket API.
    /// </summary>
    /// <param name="accessToken">The access token for authentication</param>
    /// <param name="clientName">The name for the generated token</param>
    /// <param name="lifespanDays">Token lifespan in days (default ~10 years)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The long-lived access token</returns>
    public async Task<string> GenerateLongLivedTokenAsync(
        string accessToken,
        string clientName,
        int lifespanDays = 3650,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating long-lived access token...");

        var wsUrl = BaseUrl.Replace("http://", "ws://").Replace("https://", "wss://").TrimEnd('/') + "/api/websocket";
        
        var wsClient = new PaperlessNgxWebSocketClient(_logger);
        var apiKey = await wsClient.GenerateLongLivedTokenAsync(wsUrl, accessToken, clientName, lifespanDays, cancellationToken);

        _logger.LogInformation("Long-lived access token generated successfully");
        return apiKey;
    }

    private void SetAuthorizationHeader(string accessToken)
    {
        _httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
