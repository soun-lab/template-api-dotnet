using System.Text.Json;
using FirebaseAdmin.Auth;
using TemplateApi.Api.Authorization;
using TemplateApi.Api.Models.Dtos;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Middleware;

/// <summary>
/// Autenticação e autorização por endpoint. Roda depois do roteamento e decide pelo
/// <see cref="EndpointAccessAttribute"/> da action: sem atributo, nega (403).
/// </summary>
public class FirebaseAuthMiddleware(RequestDelegate next, ILogger<FirebaseAuthMiddleware> logger)
{
    public const string UserKey = "User";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task InvokeAsync(HttpContext context)
    {
        // Sem rota casada (404) ou com método não suportado (405), o próprio ASP.NET responde.
        if (context.GetEndpoint() is not RouteEndpoint endpoint)
        {
            await next(context);
            return;
        }

        var access = endpoint.Metadata.GetMetadata<EndpointAccessAttribute>();

        if (access is PublicEndpointAttribute)
        {
            await next(context);
            return;
        }

        if (access is null)
        {
            logger.LogWarning("Endpoint {Endpoint} sem atributo de acesso; negado por padrão.", endpoint.DisplayName);
            await WriteError(context, 403, "Acesso negado.");
            return;
        }

        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
        {
            await WriteError(context, 401, "Token de autenticação não fornecido.");
            return;
        }

        AuthenticatedUser user;
        try
        {
            var verifier = context.RequestServices.GetRequiredService<IFirebaseTokenVerifier>();
            user = await verifier.VerifyAsync(authHeader["Bearer ".Length..]);
        }
        catch (FirebaseAuthException)
        {
            await WriteError(context, 401, "Token inválido ou expirado.");
            return;
        }

        if (access is AdminOnlyAttribute && !user.IsAdmin)
        {
            await WriteError(context, 403, "Apenas administradores podem acessar este recurso.");
            return;
        }

        context.Items[UserKey] = user;
        await next(context);
    }

    private static async Task WriteError(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new ErrorResponse(message), JsonOptions));
    }
}
