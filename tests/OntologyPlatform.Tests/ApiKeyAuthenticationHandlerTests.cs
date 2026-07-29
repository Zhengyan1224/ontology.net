using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using OntologyPlatform.Services.Auth;
using Xunit;

namespace OntologyPlatform.Tests;

public class ApiKeyAuthenticationHandlerTests
{
    private static ApiKeyAuthenticationHandler CreateHandler(ApiKeyConfig config, HttpContext ctx)
    {
        var options = Substitute.For<IOptionsMonitor<ApiKeyAuthenticationOptions>>();
        options.Get(Arg.Any<string>()).Returns(new ApiKeyAuthenticationOptions());
        var logger = Substitute.For<ILoggerFactory>();
        var encoder = UrlEncoder.Default;
        var clock = Substitute.For<ISystemClock>();
        var handler = new ApiKeyAuthenticationHandler(options, logger, encoder, clock, config);
        handler.InitializeAsync(new AuthenticationScheme("ApiKey", null, typeof(ApiKeyAuthenticationHandler)), ctx).GetAwaiter().GetResult();
        return handler;
    }

    [Fact]
    public async Task ValidApiKey_ReturnsSuccess()
    {
        var config = new ApiKeyConfig { Keys = ["valid-key-123"] };
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Api-Key"] = "valid-key-123";

        var handler = CreateHandler(config, ctx);
        var result = await handler.AuthenticateAsync();

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task InvalidApiKey_ReturnsFail()
    {
        var config = new ApiKeyConfig { Keys = ["valid-key-123"] };
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Api-Key"] = "invalid-key";

        var handler = CreateHandler(config, ctx);
        var result = await handler.AuthenticateAsync();

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task MissingApiKey_ReturnsNoResult()
    {
        var config = new ApiKeyConfig { Keys = ["valid-key-123"] };
        var ctx = new DefaultHttpContext();

        var handler = CreateHandler(config, ctx);
        var result = await handler.AuthenticateAsync();

        Assert.False(result.Succeeded);
        Assert.Null(result.Ticket);
    }

    [Fact]
    public async Task EmptyKeysList_ReturnsFail()
    {
        var config = new ApiKeyConfig { Keys = [] };
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Api-Key"] = "some-key";

        var handler = CreateHandler(config, ctx);
        var result = await handler.AuthenticateAsync();

        Assert.False(result.Succeeded);
    }
}
