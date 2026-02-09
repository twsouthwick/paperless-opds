using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aspire.Hosting;

/// <summary>
/// Extension methods for adding Paperless-ngx resources to the application model.
/// </summary>
public static class PaperlessNgxResourceBuilderExtensions
{
    private const string PaperlessNgxImage = "ghcr.io/paperless-ngx/paperless-ngx";
    private const string PaperlessNgxTag = "2.20.6";

    /// <summary>
    /// Adds a Paperless-ngx container resource to the application model.
    /// </summary>
    /// <param name="builder">The <see cref="IDistributedApplicationBuilder"/>.</param>
    /// <param name="name">The name of the resource.</param>
    /// <param name="port">The host port to bind to the Paperless-ngx HTTP endpoint. Defaults to 8123.</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{PaperlessNgxResource}"/>.</returns>
    public static IResourceBuilder<PaperlessNgxResource> AddPaperlessNgx(
        this IDistributedApplicationBuilder builder,
        [ResourceName] string name,
        int? port = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(name);

        var resource = new PaperlessNgxResource(name);

        return builder.AddResource(resource)
            .WithImage(PaperlessNgxImage, PaperlessNgxTag)
            .WithHttpEndpoint(
                port: port,
                targetPort: PaperlessNgxResource.DefaultPort,
                name: PaperlessNgxResource.HttpEndpointName)
            .WithHttpHealthCheck("/api/");
    }

    /// <summary>
    /// Configures Paperless-ngx to use a specific image tag.
    /// </summary>
    /// <param name="builder">The resource builder.</param>
    /// <param name="tag">The image tag to use (e.g., "stable", "latest", "2024.1.0").</param>
    /// <returns>The <see cref="IResourceBuilder{PaperlessNgxResource}"/>.</returns>
    public static IResourceBuilder<PaperlessNgxResource> WithImageTag(
        this IResourceBuilder<PaperlessNgxResource> builder,
        string tag)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(tag);

        return builder.WithImage(PaperlessNgxImage, tag);
    }

    /// <summary>
    /// Configures Paperless-ngx to use a Redis resource as its message broker and cache.
    /// </summary>
    /// <param name="builder">The resource builder.</param>
    /// <param name="redis">A reference to the Redis resource.</param>
    /// <returns>The <see cref="IResourceBuilder{PaperlessNgxResource}"/>.</returns>
    /// <remarks>
    /// Paperless-ngx requires Redis for task queuing and caching. This method sets the
    /// <c>PAPERLESS_REDIS</c> environment variable to point to the provided Redis instance.
    /// </remarks>
    public static IResourceBuilder<PaperlessNgxResource> WithRedis(
        this IResourceBuilder<PaperlessNgxResource> builder,
        IResourceBuilder<RedisResource> redis)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(redis);

        return builder
            .WaitFor(redis)
            .WithEnvironment(context =>
            {
                var endpoint = redis.Resource.PrimaryEndpoint;
                var host = endpoint.Property(EndpointProperty.Host);
                var port = endpoint.Property(EndpointProperty.Port);
                var scheme = redis.Resource.TlsEnabled ? "rediss" : "redis";

                if (redis.Resource.PasswordParameter is { } password)
                {
                    context.EnvironmentVariables["PAPERLESS_REDIS"] = ReferenceExpression.Create(
                        $"{scheme}://:{password}@{host}:{port}");
                }
                else
                {
                    context.EnvironmentVariables["PAPERLESS_REDIS"] = ReferenceExpression.Create(
                        $"{scheme}://{host}:{port}");
                }
            });
    }

    /// <summary>
    /// Adds a named volume for persisting Paperless-ngx application data (database, search index, classification model).
    /// </summary>
    /// <param name="builder">The resource builder.</param>
    /// <param name="name">The name of the volume. Defaults to an auto-generated name based on the resource name.</param>
    /// <returns>The <see cref="IResourceBuilder{PaperlessNgxResource}"/>.</returns>
    public static IResourceBuilder<PaperlessNgxResource> WithDataVolume(
        this IResourceBuilder<PaperlessNgxResource> builder,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithVolume(name ?? $"{builder.Resource.Name}-data", "/usr/src/paperless/data");
    }

    /// <summary>
    /// Adds a named volume for persisting Paperless-ngx media files (documents and thumbnails).
    /// </summary>
    /// <param name="builder">The resource builder.</param>
    /// <param name="name">The name of the volume. Defaults to an auto-generated name based on the resource name.</param>
    /// <returns>The <see cref="IResourceBuilder{PaperlessNgxResource}"/>.</returns>
    public static IResourceBuilder<PaperlessNgxResource> WithMediaVolume(
        this IResourceBuilder<PaperlessNgxResource> builder,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithVolume(name ?? $"{builder.Resource.Name}-media", "/usr/src/paperless/media");
    }

    /// <summary>
    /// Configures an admin user for Paperless-ngx, created automatically on first startup.
    /// Sets the <c>PAPERLESS_ADMIN_USER</c> and <c>PAPERLESS_ADMIN_PASSWORD</c> environment variables
    /// so the container creates the superuser automatically.
    /// </summary>
    /// <param name="builder">The resource builder.</param>
    /// <param name="username">The admin username. Defaults to "admin".</param>
    /// <param name="password">A parameter resource for the admin password. If not provided, a random password is generated.</param>
    /// <returns>The <see cref="IResourceBuilder{PaperlessNgxResource}"/>.</returns>
    public static IResourceBuilder<PaperlessNgxResource> WithAdminUser(
        this IResourceBuilder<PaperlessNgxResource> builder,
        string? username = null,
        IResourceBuilder<ParameterResource>? password = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var resource = builder.Resource;

        resource.Username = username ?? PaperlessNgxResource.DefaultUsername;

        if (password is not null)
        {
            resource.PasswordParameter = password.Resource;
        }
        else
        {
            // Create a default auto-generated password parameter
            var generatedPassword = ParameterResourceBuilderExtensions.CreateDefaultPasswordParameter(
                builder.ApplicationBuilder,
                $"{resource.Name}-password");
            resource.PasswordParameter = generatedPassword;
        }

        return builder.WithEnvironment(context =>
        {
            context.EnvironmentVariables["PAPERLESS_ADMIN_USER"] = resource.Username;
            context.EnvironmentVariables["PAPERLESS_ADMIN_PASSWORD"] = resource.PasswordParameter;
        });
    }
}
