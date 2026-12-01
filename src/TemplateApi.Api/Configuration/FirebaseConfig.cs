using FirebaseAdmin;
using Google.Api.Gax;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;

namespace TemplateApi.Api.Configuration;

/// <summary>
/// Firebase Admin e Firestore do projeto do ambiente. Três modos:
/// <list type="bullet">
///   <item>Geração do OpenAPI no build: nada conecta.</item>
///   <item>Emulador (<c>FIRESTORE_EMULATOR_HOST</c> definido): sem credencial, para rodar e testar localmente.
///         Com <c>FIREBASE_AUTH_EMULATOR_HOST</c>, o Admin SDK também aceita os tokens do emulador do Auth.</item>
///   <item>Nuvem: service account em <c>Firebase:ServiceAccountKeyPath</c> ou <c>GOOGLE_APPLICATION_CREDENTIALS</c>.</item>
/// </list>
/// O projeto vem de <c>Firebase:ProjectId</c>, que o deploy preenche com o projeto do ambiente
/// (<c>vars.GCP_PROJECT_DEV</c>, <c>_HOM</c>, <c>_PROD</c>). Nenhum projeto de verdade fica escrito em arquivo.
/// </summary>
public static class FirebaseConfig
{
    public const string EmulatorHostVariable = "FIRESTORE_EMULATOR_HOST";
    public const string AuthEmulatorHostVariable = "FIREBASE_AUTH_EMULATOR_HOST";

    public static bool UsingEmulator =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(EmulatorHostVariable));

    public static IServiceCollection AddFirebase(this IServiceCollection services, IConfiguration configuration)
    {
        if (BuildTime.IsGeneratingOpenApi)
        {
            // Registro existe para a validação do DI passar; nada usa o banco ao gerar o documento.
            services.AddSingleton<FirestoreDb>(_ =>
                throw new InvalidOperationException("Firestore indisponível durante a geração do OpenAPI."));
            return services;
        }

        var projectId = configuration["Firebase:ProjectId"];
        if (string.IsNullOrEmpty(projectId))
            throw new InvalidOperationException(
                "Firebase:ProjectId não configurado. Localmente, rode com o emulador (perfil 'emulador'); " +
                "na nuvem, o deploy preenche com o projeto do ambiente.");

        if (UsingEmulator)
        {
            if (FirebaseApp.DefaultInstance == null)
            {
                FirebaseApp.Create(new AppOptions
                {
                    ProjectId = projectId,
                    Credential = GoogleCredential.FromAccessToken("emulator"),
                });
            }

            services.AddSingleton(new FirestoreDbBuilder
            {
                ProjectId = projectId,
                EmulatorDetection = EmulatorDetection.EmulatorOnly,
            }.Build());
            return services;
        }

        var credentialPath = configuration["Firebase:ServiceAccountKeyPath"]
            ?? Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");
        if (string.IsNullOrEmpty(credentialPath))
            throw new InvalidOperationException(
                "Service account do Firebase não configurada. Defina Firebase:ServiceAccountKeyPath " +
                "ou GOOGLE_APPLICATION_CREDENTIALS, ou rode com o emulador (FIRESTORE_EMULATOR_HOST).");

        var credential = CredentialFactory.FromFile<ServiceAccountCredential>(credentialPath).ToGoogleCredential();

        if (FirebaseApp.DefaultInstance == null)
            FirebaseApp.Create(new AppOptions { Credential = credential, ProjectId = projectId });

        services.AddSingleton(new FirestoreDbBuilder { ProjectId = projectId, Credential = credential }.Build());
        return services;
    }
}
