using FluentAssertions;
using TemplateApi.Api.Configuration;
using TemplateApi.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace TemplateApi.Api.Tests.Middleware;

public class EnvGateMiddlewareTests
{
    private const string Key = "chave-do-dev-1234";

    private bool _nextCalled;

    private EnvGateMiddleware Middleware(string? key)
    {
        var settings = new Dictionary<string, string?>();
        if (key != null)
            settings[EnvGateConfig.KeySetting] = key;

        return new EnvGateMiddleware(
            _ => { _nextCalled = true; return Task.CompletedTask; },
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }

    private static DefaultHttpContext Request(string path = "/v1/items", string method = "GET", string? header = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Method = method;
        context.Response.Body = new MemoryStream();
        if (header != null)
            context.Request.Headers[EnvGateMiddleware.HeaderName] = header;
        return context;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Without_a_configured_key_everything_passes(string? key)
    {
        await Middleware(key).InvokeAsync(Request());

        _nextCalled.Should().BeTrue("PROD e a máquina local não têm barreira");
    }

    [Fact]
    public async Task Right_key_passes()
    {
        await Middleware(Key).InvokeAsync(Request(header: Key));

        _nextCalled.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("chave-errada")]
    [InlineData("chave-do-dev-12345")]
    [InlineData("CHAVE-DO-DEV-1234")]
    public async Task Missing_or_wrong_key_is_an_empty_404(string? header)
    {
        var context = Request(header: header);

        await Middleware(Key).InvokeAsync(context);

        _nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(404);
        context.Response.Body.Length.Should().Be(0, "não anuncia que existe uma API ali");
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/HEALTH")]
    public async Task Health_is_free_for_the_startup_probe(string path)
    {
        await Middleware(Key).InvokeAsync(Request(path: path));

        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Cors_preflight_is_free()
    {
        await Middleware(Key).InvokeAsync(Request(method: "OPTIONS"));

        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task OpenApi_stays_behind_the_gate()
    {
        var context = Request(path: "/openapi/v1.json");

        await Middleware(Key).InvokeAsync(context);

        context.Response.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task Configured_key_is_trimmed()
    {
        await Middleware($"  {Key}\n").InvokeAsync(Request(header: Key));

        _nextCalled.Should().BeTrue("valor colado no Secret Manager costuma vir com quebra de linha");
    }
}
