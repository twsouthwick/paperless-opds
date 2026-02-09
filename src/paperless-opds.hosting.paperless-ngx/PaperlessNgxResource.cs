namespace Aspire.Hosting.ApplicationModel;

/// <summary>
/// Represents a Paperless-ngx resource.
/// </summary>
/// <param name="name">The name of the resource.</param>
public class PaperlessNgxResource(string name) : ContainerResource(name), IResourceWithConnectionString
{
    internal const string HttpEndpointName = "http";
    internal const int DefaultPort = 8000;
    internal const string DefaultUsername = "admin";

    private EndpointReference? _httpEndpoint;

    /// <summary>
    /// Gets the HTTP endpoint for the Paperless-ngx server.
    /// </summary>
    public EndpointReference HttpEndpoint => _httpEndpoint ??= new EndpointReference(this, HttpEndpointName);

    /// <summary>
    /// Gets the connection string expression for connecting to the Paperless-ngx server.
    /// </summary>
    public ReferenceExpression ConnectionStringExpression =>
        ReferenceExpression.Create($"{HttpEndpoint.Property(EndpointProperty.Url)}");

    /// <summary>
    /// Gets or sets the admin username for Paperless-ngx setup.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the password parameter for Paperless-ngx setup.
    /// </summary>
    public ParameterResource? PasswordParameter { get; set; }

    /// <summary>
    /// Gets or sets the API key parameter that will be populated after setup completes.
    /// </summary>
    public ParameterResource? ApiKeyParameter { get; set; }

    /// <summary>
    /// Gets or sets the generated API key after setup completes. This is set at runtime.
    /// </summary>
    public string? GeneratedApiKey { get; set; }
}
