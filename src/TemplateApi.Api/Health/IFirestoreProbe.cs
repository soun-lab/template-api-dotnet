namespace TemplateApi.Api.Health;

/// <summary>Uma leitura mínima no Firestore, só para provar que credencial, rede e projeto respondem.</summary>
public interface IFirestoreProbe
{
    Task PingAsync(CancellationToken cancellationToken);
}
