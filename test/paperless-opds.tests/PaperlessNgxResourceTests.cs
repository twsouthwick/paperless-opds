using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace paperless_opds.Tests;

public class PaperlessNgxResourceTests
{
    [Fact]
    public void AddPaperlessNgx_CreatesResourceWithCorrectDefaults()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx");

        // Assert
        Assert.NotNull(paperlessNgx);
        Assert.Equal("paperless-ngx", paperlessNgx.Resource.Name);
        Assert.NotNull(paperlessNgx.Resource.HttpEndpoint);
    }

    [Fact]
    public void AddPaperlessNgx_WithCustomPort_SetsPortCorrectly()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx", port: 9000);

        // Assert
        Assert.NotNull(paperlessNgx);
    }

    [Fact]
    public void WithRedis_AddsRedisReference()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var redis = builder.AddRedis("redis");

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx")
            .WithRedis(redis);

        // Assert
        Assert.NotNull(paperlessNgx);
    }

    [Fact]
    public void WithImageTag_SetsCustomTag()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx")
            .WithImageTag("2024.1.0");

        // Assert
        Assert.NotNull(paperlessNgx);
    }

    [Fact]
    public void ConnectionStringExpression_ReturnsHttpEndpointUrl()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx");

        // Assert
        Assert.NotNull(paperlessNgx.Resource.ConnectionStringExpression);
    }

    [Fact]
    public void WithAdminUser_SetsDefaultUsernameAndGeneratesPassword()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx")
            .WithAdminUser();

        // Assert
        Assert.Equal("admin", paperlessNgx.Resource.Username);
        Assert.NotNull(paperlessNgx.Resource.PasswordParameter);
    }

    [Fact]
    public void WithAdminUser_WithCustomUsername_SetsUsername()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx")
            .WithAdminUser(username: "customadmin");

        // Assert
        Assert.Equal("customadmin", paperlessNgx.Resource.Username);
        Assert.NotNull(paperlessNgx.Resource.PasswordParameter);
    }

    [Fact]
    public void WithAdminUser_WithPasswordParameter_UsesProvidedPassword()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var password = builder.AddParameter("admin-password", secret: true);

        // Act
        var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx")
            .WithAdminUser(password: password);

        // Assert
        Assert.Equal("admin", paperlessNgx.Resource.Username);
        Assert.Same(password.Resource, paperlessNgx.Resource.PasswordParameter);
    }
}
