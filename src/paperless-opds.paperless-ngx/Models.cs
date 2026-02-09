namespace PaperlessNgx;

/// <summary>
/// Represents an onboarding step in Home Assistant setup.
/// </summary>
public sealed class OnboardingStep
{
    /// <summary>
    /// The step identifier.
    /// </summary>
    public string Step { get; set; } = "";

    /// <summary>
    /// Whether the step has been completed.
    /// </summary>
    public bool Done { get; set; }
}

/// <summary>
/// Response from token exchange containing access and refresh tokens.
/// </summary>
public sealed class TokenResponse
{
    /// <summary>
    /// The access token for API authentication.
    /// </summary>
    public string AccessToken { get; set; } = "";

    /// <summary>
    /// The refresh token for obtaining new access tokens.
    /// </summary>
    public string RefreshToken { get; set; } = "";

    /// <summary>
    /// Token expiration time in seconds.
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// The token type (typically "Bearer").
    /// </summary>
    public string TokenType { get; set; } = "";
}

/// <summary>
/// Request to create a user during onboarding.
/// </summary>
internal sealed class CreateUserRequest
{
    public string ClientId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string Language { get; set; } = "en";
}

/// <summary>
/// Response from user creation containing an auth code.
/// </summary>
internal sealed class CreateUserResponse
{
    public string AuthCode { get; set; } = "";
}

/// <summary>
/// Request to complete the integration onboarding step.
/// </summary>
internal sealed class IntegrationRequest
{
    public string ClientId { get; set; } = "";
    public string RedirectUri { get; set; } = "";
}
