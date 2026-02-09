using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace PaperlessNgx;

/// <summary>
/// WebSocket client for communicating with Paperless-ngx's WebSocket API.
/// </summary>
public sealed class PaperlessNgxWebSocketClient
{
    private readonly ILogger _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Creates a new WebSocket client for Paperless-ngx.
    /// </summary>
    /// <param name="logger">Logger instance</param>
    public PaperlessNgxWebSocketClient(ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates a long-lived access token via the WebSocket API.
    /// </summary>
    /// <param name="wsUrl">The WebSocket URL (e.g., ws://localhost:8123/api/websocket)</param>
    /// <param name="accessToken">The access token for authentication</param>
    /// <param name="clientName">The name for the generated token</param>
    /// <param name="lifespanDays">Token lifespan in days (default ~10 years)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The generated long-lived access token</returns>
    public async Task<string> GenerateLongLivedTokenAsync(
        string wsUrl,
        string accessToken,
        string clientName,
        int lifespanDays = 3650,
        CancellationToken cancellationToken = default)
    {
        using var ws = new ClientWebSocket();

        _logger.LogDebug("Connecting to Paperless-ngx WebSocket at {Url}", wsUrl);
        await ws.ConnectAsync(new Uri(wsUrl), cancellationToken);

        // Wait for auth_required message
        var message = await ReceiveMessageAsync(ws, cancellationToken);
        var authRequired = JsonSerializer.Deserialize<WebSocketMessage>(message, JsonOptions);

        if (authRequired?.Type != "auth_required")
        {
            throw new InvalidOperationException($"Expected auth_required message, got: {authRequired?.Type}");
        }

        _logger.LogDebug("Received auth_required, sending access token");

        // Send auth message
        var authMessage = new AuthMessage
        {
            Type = "auth",
            AccessToken = accessToken
        };
        await SendMessageAsync(ws, authMessage, cancellationToken);

        // Wait for auth_ok
        message = await ReceiveMessageAsync(ws, cancellationToken);
        var authResult = JsonSerializer.Deserialize<WebSocketMessage>(message, JsonOptions);

        if (authResult?.Type == "auth_invalid")
        {
            throw new InvalidOperationException($"Authentication failed: {authResult.Message}");
        }

        if (authResult?.Type != "auth_ok")
        {
            throw new InvalidOperationException($"Expected auth_ok message, got: {authResult?.Type}");
        }

        _logger.LogDebug("Authentication successful, requesting long-lived token");

        // Request long-lived access token
        var tokenRequest = new LongLivedTokenRequest
        {
            Id = 1,
            Type = "auth/long_lived_access_token",
            ClientName = clientName,
            Lifespan = lifespanDays
        };
        await SendMessageAsync(ws, tokenRequest, cancellationToken);

        // Wait for response
        message = await ReceiveMessageAsync(ws, cancellationToken);
        var tokenResponse = JsonSerializer.Deserialize<LongLivedTokenResponse>(message, JsonOptions);

        if (tokenResponse?.Success != true)
        {
            throw new InvalidOperationException($"Failed to generate long-lived token: {tokenResponse?.Error?.Message}");
        }

        if (string.IsNullOrEmpty(tokenResponse.Result))
        {
            throw new InvalidOperationException("No token returned in response");
        }

        _logger.LogDebug("Long-lived access token generated successfully");

        // Close the WebSocket gracefully
        await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", cancellationToken);

        return tokenResponse.Result;
    }

    private static async Task SendMessageAsync<T>(ClientWebSocket ws, T message, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(message, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
    }

    private static async Task<string> ReceiveMessageAsync(ClientWebSocket ws, CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        var result = new StringBuilder();

        WebSocketReceiveResult receiveResult;
        do
        {
            receiveResult = await ws.ReceiveAsync(buffer, cancellationToken);
            result.Append(Encoding.UTF8.GetString(buffer, 0, receiveResult.Count));
        }
        while (!receiveResult.EndOfMessage);

        return result.ToString();
    }

    #region WebSocket Message Types

    private sealed class WebSocketMessage
    {
        public string Type { get; set; } = "";
        public string? Message { get; set; }
    }

    private sealed class AuthMessage
    {
        public string Type { get; set; } = "";
        public string AccessToken { get; set; } = "";
    }

    private sealed class LongLivedTokenRequest
    {
        public int Id { get; set; }
        public string Type { get; set; } = "";
        public string ClientName { get; set; } = "";
        public int Lifespan { get; set; }
    }

    private sealed class LongLivedTokenResponse
    {
        public int Id { get; set; }
        public string Type { get; set; } = "";
        public bool Success { get; set; }
        public string? Result { get; set; }
        public ErrorInfo? Error { get; set; }
    }

    private sealed class ErrorInfo
    {
        public string? Code { get; set; }
        public string? Message { get; set; }
    }

    #endregion
}
