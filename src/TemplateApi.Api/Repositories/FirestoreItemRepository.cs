using Google.Cloud.Firestore;
using TemplateApi.Api.Models;

namespace TemplateApi.Api.Repositories;

/// <summary>
/// Itens no Firestore. A lista usa o índice composto (active, name) declarado em <c>firestore.indexes.json</c>;
/// o emulador não exige índice, a nuvem sim.
/// </summary>
public class FirestoreItemRepository(FirestoreDb db) : IItemRepository
{
    private CollectionReference Items => db.Collection(Item.Collection);

    public async Task<IReadOnlyList<Item>> ListActiveAsync(int limit)
    {
        var snapshot = await Items
            .WhereEqualTo("active", true)
            .OrderBy("name")
            .Limit(limit)
            .GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<Item>()).ToList();
    }

    public async Task<Item?> GetAsync(string id)
    {
        var snapshot = await Items.Document(id).GetSnapshotAsync();
        return snapshot.Exists ? snapshot.ConvertTo<Item>() : null;
    }

    public async Task<Item?> FindActiveByNameKeyAsync(string nameKey)
    {
        var snapshot = await Items
            .WhereEqualTo("nameKey", nameKey)
            .WhereEqualTo("active", true)
            .Limit(1)
            .GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<Item>()).FirstOrDefault();
    }

    public string NewId() => Items.Document().Id;

    // Create (e não Set): se o id já existir, o Firestore recusa em vez de sobrescrever.
    public Task CreateAsync(Item item) => Items.Document(item.Id).CreateAsync(item);
}
