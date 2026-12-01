using TemplateApi.Api.Middleware;

namespace TemplateApi.Api.Configuration;

/// <summary>
/// Barreira de DEV e HOM. A chave vem do Secret Manager (<c>env-key-dev</c>, <c>env-key-hom</c>),
/// montada pelo deploy (<c>api-deploy</c> do soun-lab/workflows) como <c>EnvGate__Key</c>. Sem a chave (PROD, máquina local), nada muda.
/// </summary>
public static class EnvGateConfig
{
    public const string KeySetting = "EnvGate:Key";

    /// <summary>Precisa vir antes de tudo, para nem o roteamento responder sem a chave.</summary>
    public static IApplicationBuilder UseEnvGate(this IApplicationBuilder app) =>
        app.UseMiddleware<EnvGateMiddleware>();
}
