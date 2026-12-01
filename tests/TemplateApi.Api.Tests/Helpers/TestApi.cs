using System.Net.Http.Headers;
using System.Text.Json;
using FirebaseAdmin;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TemplateApi.Api.Configuration;
using TemplateApi.Api.Middleware;
using TemplateApi.Api.Repositories;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Tests.Helpers;

/// <summary>Tokens aceitos pelo verificador falso: um de admin e um de conta comum.</summary>
public class FakeTokenVerifier : IFirebaseTokenVerifier
{
    public const string AdminToken = "token-admin";
    public const string UserToken = "token-user";

    public Task<AuthenticatedUser> VerifyAsync(string idToken) => idToken switch
    {
        AdminToken => Task.FromResult(new AuthenticatedUser("admin-1", "admin@exemplo.com", true)),
        UserToken => Task.FromResult(new AuthenticatedUser("user-1", "user@exemplo.com", false)),
        _ => throw FirebaseExceptionHelper.CreateAuthException(ErrorCode.Unauthenticated, "token inválido"),
    };
}

/// <summary>
/// Sobe a API de verdade (controllers, barreira, middleware de acesso, formato de erro) em memória,
/// trocando só o Firestore por um repositório em memória e o Firebase Auth por tokens falsos.
/// </summary>
public sealed class TestApi : IAsyncDisposable
{
    public InMemoryItemRepository Items { get; } = new();
    public HttpClient Client { get; private set; } = null!;
    private WebApplication _app = null!;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <param name="envKey">Com chave, a barreira de DEV/HOM fica ligada, como na nuvem.</param>
    public static async Task<TestApi> StartAsync(string? envKey = null)
    {
        var api = new TestApi();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        if (envKey != null)
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { [EnvGateConfig.KeySetting] = envKey });

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IItemRepository>(api.Items);
        builder.Services.AddScoped<ItemService>();
        builder.Services.AddSingleton<IFirebaseTokenVerifier, FakeTokenVerifier>();

        builder.Services.AddControllers().AddApplicationPart(typeof(Program).Assembly);
        builder.Services.AddApiErrors();

        api._app = builder.Build();
        api._app.UseEnvGate();
        api._app.UseRouting();
        api._app.UseMiddleware<FirebaseAuthMiddleware>();
        api._app.MapControllers();

        await api._app.StartAsync();
        api.Client = api._app.GetTestClient();
        return api;
    }

    public HttpRequestMessage Request(HttpMethod method, string url, string? token = null, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null)
            request.Content = System.Net.Http.Json.JsonContent.Create(body, options: Json);
        return request;
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token = null, object? body = null)
    {
        using var request = Request(method, url, token, body);
        return await Client.SendAsync(request);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}
