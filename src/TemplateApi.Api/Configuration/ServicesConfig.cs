using Microsoft.Extensions.DependencyInjection.Extensions;
using TemplateApi.Api.Repositories;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Configuration;

/// <summary>Registro dos serviços da API. Cada domínio novo ganha o seu <c>AddXxx</c> aqui.</summary>
public static class ServicesConfig
{
    /// <summary>Validação do token do Firebase (usada pelo <see cref="Middleware.FirebaseAuthMiddleware"/>).</summary>
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        services.AddSingleton<IFirebaseTokenVerifier, FirebaseTokenVerifier>();
        return services;
    }

    /// <summary>Domínio de exemplo: troque pelo do produto.</summary>
    public static IServiceCollection AddItems(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IItemRepository, FirestoreItemRepository>();
        services.AddScoped<ItemService>();
        return services;
    }
}
