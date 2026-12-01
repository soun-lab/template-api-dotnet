using System.Collections.Concurrent;
using TemplateApi.Api.Models;
using TemplateApi.Api.Repositories;

namespace TemplateApi.Api.Tests.Helpers;

/// <summary>Repositório em memória com o mesmo comportamento do Firestore, para testar services e endpoints.</summary>
public class InMemoryItemRepository : IItemRepository
{
    private readonly ConcurrentDictionary<string, Item> _items = new();
    private int _nextId;

    public IReadOnlyCollection<Item> All => _items.Values.ToList();

    public Task<IReadOnlyList<Item>> ListActiveAsync(int limit) =>
        Task.FromResult<IReadOnlyList<Item>>(_items.Values
            .Where(i => i.Active)
            .OrderBy(i => i.Name, StringComparer.Ordinal)
            .Take(limit)
            .ToList());

    public Task<Item?> GetAsync(string id) => Task.FromResult(_items.GetValueOrDefault(id));

    public Task<Item?> FindActiveByNameKeyAsync(string nameKey) =>
        Task.FromResult(_items.Values.FirstOrDefault(i => i.Active && i.NameKey == nameKey));

    public string NewId() => $"item-{Interlocked.Increment(ref _nextId):000}";

    public Task CreateAsync(Item item)
    {
        if (!_items.TryAdd(item.Id, item))
            throw new InvalidOperationException($"O item {item.Id} já existe.");
        return Task.CompletedTask;
    }

    public void Add(Item item) => _items[item.Id] = item;
}
