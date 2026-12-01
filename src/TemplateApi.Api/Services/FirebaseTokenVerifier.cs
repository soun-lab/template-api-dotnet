using FirebaseAdmin.Auth;

namespace TemplateApi.Api.Services;

/// <summary>Conta dona do token. <see cref="IsAdmin"/> vem da custom claim <c>admin</c>.</summary>
public sealed record AuthenticatedUser(string Uid, string Email, bool IsAdmin)
{
    public const string AdminClaim = "admin";
}

/// <summary>Valida o ID token do Firebase. Existe para o middleware ser testável sem o <c>FirebaseAuth</c> estático.</summary>
public interface IFirebaseTokenVerifier
{
    /// <exception cref="FirebaseAuthException">Token inválido ou expirado.</exception>
    Task<AuthenticatedUser> VerifyAsync(string idToken);
}

public class FirebaseTokenVerifier : IFirebaseTokenVerifier
{
    public async Task<AuthenticatedUser> VerifyAsync(string idToken)
    {
        var decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
        var email = decoded.Claims.TryGetValue("email", out var e) ? e?.ToString() ?? string.Empty : string.Empty;
        var isAdmin = decoded.Claims.TryGetValue(AuthenticatedUser.AdminClaim, out var a) && a is true;
        return new AuthenticatedUser(decoded.Uid, email, isAdmin);
    }
}
