using System.Security.Cryptography;
using System.Text;
using TemplateApi.Api.Configuration;

namespace TemplateApi.Api.Middleware;

/// <summary>
/// Barreira de DEV e HOM: com <c>EnvGate:Key</c> configurada, toda requisição precisa do header
/// <c>X-Env-Key</c> com o valor certo; sem ele, 404 sem corpo, para não anunciar que existe uma API ali.
/// PROD não tem a chave e passa direto. Ficam livres o <c>/health</c> (a startup probe do Cloud Run não manda
/// header) e o preflight <c>OPTIONS</c> do CORS (o navegador não manda header customizado nele).
/// </summary>
public class EnvGateMiddleware
{
    public const string HeaderName = "X-Env-Key";

    private readonly RequestDelegate _next;
    private readonly byte[]? _key;

    public EnvGateMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        var key = configuration[EnvGateConfig.KeySetting];
        _key = string.IsNullOrWhiteSpace(key) ? null : Encoding.UTF8.GetBytes(key.Trim());
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (_key is null || IsExempt(context.Request) || HasValidKey(context.Request))
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status404NotFound;
    }

    private static bool IsExempt(HttpRequest request) =>
        HttpMethods.IsOptions(request.Method) ||
        request.Path.Equals(HealthConfig.Path, StringComparison.OrdinalIgnoreCase);

    private bool HasValidKey(HttpRequest request)
    {
        var sent = request.Headers[HeaderName].ToString();
        if (sent.Length == 0)
            return false;

        // Tempo constante: a comparação não revela quantos caracteres batem.
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), _key);
    }
}
