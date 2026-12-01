using System.Net;
using System.Text.Json;
using FluentAssertions;
using TemplateApi.Api.Configuration;
using TemplateApi.Api.Health;
using TemplateApi.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace TemplateApi.Api.Tests.Health;

/// <summary>
/// Sobe só o necessário (roteamento, FirebaseAuthMiddleware real e /health), sem credencial do Firebase.
/// </summary>
public class HealthEndpointTests : IAsyncLifetime
{
    private readonly Mock<IFirestoreProbe> _probe = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(_probe.Object);
        builder.Services.AddHealth();

        _app = builder.Build();
        _app.UseRouting();
        _app.UseMiddleware<FirebaseAuthMiddleware>();
        _app.MapHealth();

        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    [Fact]
    public async Task Health_is_public_and_reports_firestore()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await Json(response);
        body.GetProperty("status").GetString().Should().Be("healthy");
        body.GetProperty("checks").GetProperty("firestore").GetString().Should().Be("healthy");
    }

    [Fact]
    public async Task Invalid_token_does_not_change_the_result()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Authorization = new("Bearer", "lixo");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Firestore_down_returns_503_without_error_details()
    {
        _probe.Setup(p => p.PingAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("detalhe interno da credencial"));

        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().NotContain("detalhe interno");
        (await Json(response)).GetProperty("status").GetString().Should().Be("unhealthy");
    }
}
