using TemplateApi.Api.Models;

namespace TemplateApi.Api.Repositories;

public interface IItemRepository
{
    /// <summary>Itens ativos em ordem de nome.</summary>
    Task<IReadOnlyList<Item>> ListActiveAsync(int limit);

    Task<Item?> GetAsync(string id);

    /// <summary>Item ativo com o mesmo nome normalizado, se houver.</summary>
    Task<Item?> FindActiveByNameKeyAsync(string nameKey);

    /// <summary>Reserva o id de um novo documento, antes da gravação.</summary>
    string NewId();

    Task CreateAsync(Item item);
}
