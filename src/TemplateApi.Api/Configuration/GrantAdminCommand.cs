using FirebaseAdmin.Auth;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Configuration;

/// <summary>
/// Dá a claim <c>admin</c> a uma conta já criada no Firebase Auth. É o único jeito de criar um admin.
/// A conta precisa entrar de novo (ou renovar o token) para a claim valer.
/// Uso: <c>dotnet run --project src/TemplateApi.Api -- --grant-admin email@dominio</c>.
/// </summary>
public static class GrantAdminCommand
{
    public const string Argument = "--grant-admin";

    /// <returns>O e-mail informado, ou <c>null</c> se o comando não foi pedido.</returns>
    /// <exception cref="ArgumentException">Comando pedido sem e-mail.</exception>
    public static string? ParseEmail(string[] args)
    {
        var index = Array.IndexOf(args, Argument);
        if (index < 0)
            return null;

        var email = index + 1 < args.Length ? args[index + 1].Trim() : string.Empty;
        return email.Contains('@') && !email.StartsWith("--")
            ? email
            : throw new ArgumentException($"Uso: {Argument} email@dominio");
    }

    /// <summary>Junta a claim às que a conta já tem, sem apagar as outras.</summary>
    internal static Dictionary<string, object> WithAdmin(IReadOnlyDictionary<string, object>? current)
    {
        var claims = current?.ToDictionary(c => c.Key, c => c.Value) ?? [];
        claims[AuthenticatedUser.AdminClaim] = true;
        return claims;
    }

    public static async Task RunAsync(string email, ILogger logger)
    {
        var user = await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(email);
        if (user.CustomClaims.TryGetValue(AuthenticatedUser.AdminClaim, out var value) && value is true)
        {
            logger.LogInformation("{Email} já é admin.", email);
            return;
        }

        await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(user.Uid, WithAdmin(user.CustomClaims));
        logger.LogInformation("{Email} ({Uid}) agora é admin. Entre de novo para a claim valer.", email, user.Uid);
    }
}
