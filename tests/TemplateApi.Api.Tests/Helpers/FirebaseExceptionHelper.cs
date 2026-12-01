using System.Reflection;
using FirebaseAdmin;
using FirebaseAdmin.Auth;

namespace TemplateApi.Api.Tests.Helpers;

internal static class FirebaseExceptionHelper
{
    internal static FirebaseAuthException CreateAuthException(
        ErrorCode code, string message, AuthErrorCode? authCode = null)
    {
        var ctor = typeof(FirebaseAuthException).GetConstructors(
            BindingFlags.NonPublic | BindingFlags.Instance)[0];

        return (FirebaseAuthException)ctor.Invoke([code, message, authCode, null, null]);
    }
}
