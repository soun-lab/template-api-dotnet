using Google.Cloud.Firestore;

namespace TemplateApi.Api.Health;

public class FirestoreProbe(FirestoreDb db) : IFirestoreProbe
{
    // O documento não precisa existir: a leitura de um ausente também passa pela autenticação
    // e custa uma leitura. O Admin SDK ignora as regras deny-all do firestore.rules.
    public Task PingAsync(CancellationToken cancellationToken) =>
        db.Collection("_health").Document("probe").GetSnapshotAsync(cancellationToken);
}
