using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using TemplateApi.Api.Authorization;
using TemplateApi.Api.Models.Dtos;

namespace TemplateApi.Api.Configuration;

/// <summary>
/// Documento OpenAPI do contrato v1 com o app. O build gera <c>openapi/TemplateApi.Api.json</c>, versionado;
/// toda rota que não é <c>[PublicEndpoint]</c> aparece exigindo o token Bearer.
/// </summary>
public static class OpenApiConfig
{
    public const string Title = "Template API";
    public const string BearerScheme = "Bearer";

    /// <summary>Respostas de erro possíveis em qualquer rota, todas no formato <see cref="ErrorResponse"/>.</summary>
    private static readonly int[] ErrorStatuses =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict,
        StatusCodes.Status500InternalServerError
    ];

    public static IServiceCollection AddApiDocument(this IServiceCollection services)
    {
        services.Configure<MvcOptions>(options =>
        {
            foreach (var status in ErrorStatuses)
                options.Filters.Add(new ProducesResponseTypeAttribute(typeof(ErrorResponse), status));
        });

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = Title;
                document.Info.Version = "v1";
                document.Info.Description = $"Contrato da {Title} com o app. Mudança que quebra formato vai para /v2.";

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "idToken do Firebase Auth da conta logada no app."
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                // Mesma regra do FirebaseAuthMiddleware: vale o atributo mais próximo da action.
                var access = context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<EndpointAccessAttribute>()
                    .LastOrDefault();

                if (access is not PublicEndpointAttribute)
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = []
                    });
                }
                return Task.CompletedTask;
            });
        });

        return services;
    }
}
