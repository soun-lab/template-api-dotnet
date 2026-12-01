using Google.Cloud.Firestore;

namespace TemplateApi.Api.Models;

/// <summary>Domínio de exemplo, em <c>items/{id}</c>. Troque pelo do produto.</summary>
[FirestoreData(UnknownPropertyHandling = UnknownPropertyHandling.Ignore)]
public class Item
{
    public const string Collection = "items";

    [FirestoreDocumentId]
    public string Id { get; set; } = string.Empty;

    [FirestoreProperty("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Nome normalizado (minúsculas, sem acento), para achar repetidos.</summary>
    [FirestoreProperty("nameKey")]
    public string NameKey { get; set; } = string.Empty;

    [FirestoreProperty("description")]
    public string? Description { get; set; }

    /// <summary>Item desativado some das listas, mas não é apagado.</summary>
    [FirestoreProperty("active")]
    public bool Active { get; set; } = true;

    [FirestoreProperty("createdAt")]
    public Timestamp CreatedAt { get; set; }

    /// <summary>Uid de quem criou (ou <c>seed</c>).</summary>
    [FirestoreProperty("createdBy")]
    public string CreatedBy { get; set; } = string.Empty;
}
