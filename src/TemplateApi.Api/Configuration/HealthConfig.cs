using System.Text.Json;
using TemplateApi.Api.Authorization;
using TemplateApi.Api.Health;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TemplateApi.Api.Configuration;

/// <summary>GET /health público, checando o Firestore; usado como startup probe do Cloud Run.</summary>
public static class HealthConfig
{
    public const string Path = "/health";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static IServiceCollection AddHealth(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IFirestoreProbe, FirestoreProbe>();
        // Singleton para o cache sobreviver entre requisições.
        services.AddSingleton<FirestoreHealthCheck>();

        services.AddHealthChecks()
            .AddCheck<FirestoreHealthCheck>("firestore");

        return services;
    }

    public static IEndpointConventionBuilder MapHealth(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapHealthChecks(Path, new HealthCheckOptions { ResponseWriter = WriteResponse })
            .WithMetadata(new PublicEndpointAttribute());

    // Só o status de cada check: descrição e exceção ficam no log, nunca na resposta pública.
    private static Task WriteResponse(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var body = new
        {
            status = Lower(report.Status),
            checks = report.Entries.ToDictionary(e => e.Key, e => Lower(e.Value.Status))
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }

    private static string Lower(HealthStatus status) => status.ToString().ToLowerInvariant();
}
