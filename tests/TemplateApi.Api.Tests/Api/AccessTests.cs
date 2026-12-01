using System.Net;
using System.Text.Json;
using FluentAssertions;
using TemplateApi.Api.Tests.Helpers;

namespace TemplateApi.Api.Tests.Api;

/// <summary>A barreira de DEV/HOM e as regras de acesso, com a API de verdade em memória.</summary>
public class AccessTests
{
    private const string EnvKey = "chave-do-dev-1234";

    [Theory]
    [InlineData("GET", "/v1/items")]
    [InlineData("GET", "/v1/items/item-001")]
    [InlineData("POST", "/v1/items")]
    [InlineData("GET", "/v1/me")]
    [InlineData("GET", "/rota-que-nao-existe")]
    public async Task With_an_env_key_any_route_without_it_is_an_empty_404(string method, string url)
    {
        await using var api = await TestApi.StartAsync(EnvKey);

        var response = await api.SendAsync(new HttpMethod(method), url, FakeTokenVerifier.AdminToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty("não anuncia que existe uma API ali");
    }

    [Fact]
    public async Task With_the_env_key_the_request_goes_through()
    {
        await using var api = await TestApi.StartAsync(EnvKey);
        using var request = api.Request(HttpMethod.Get, "/v1/items");
        request.Headers.Add("X-Env-Key", EnvKey);

        var response = await api.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Public_route_needs_no_token()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Get, "/v1/items");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Protected_route_without_token_is_401()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Get, "/v1/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Message(response)).Should().Be("Token de autenticação não fornecido.");
    }

    [Fact]
    public async Task Invalid_token_is_401()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Get, "/v1/me", "token-falso");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Message(response)).Should().Be("Token inválido ou expirado.");
    }

    [Fact]
    public async Task Me_returns_the_token_owner()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Get, "/v1/me", FakeTokenVerifier.UserToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("uid").GetString().Should().Be("user-1");
        body.GetProperty("isAdmin").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Admin_route_with_a_common_account_is_403()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Post, "/v1/items", FakeTokenVerifier.UserToken, new { name = "Novo" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        api.Items.All.Should().BeEmpty();
    }

    private static async Task<string?> Message(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("message").GetString();
}
