namespace TemplateApi.Api.Configuration;

/// <summary>CORS restrito às origens declaradas em Cors:AllowedOrigins de cada ambiente.</summary>
public static class CorsConfig
{
    public const string AllowedOriginsKey = "Cors:AllowedOrigins";

    public static IServiceCollection AddCorsFromConfig(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection(AllowedOriginsKey).Get<string[]>() ?? [];

        // Lista vazia não emite cabeçalho CORS: só bloqueia JS em navegador de outra origem.
        // App nativo, Postman e curl não passam por CORS e seguem funcionando.
        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins(origins)
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        return services;
    }
}
