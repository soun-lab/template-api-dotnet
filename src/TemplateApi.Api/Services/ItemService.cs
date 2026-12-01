using System.Globalization;
using System.Text;
using Google.Cloud.Firestore;
using TemplateApi.Api.Exceptions;
using TemplateApi.Api.Models;
using TemplateApi.Api.Models.Dtos;
using TemplateApi.Api.Repositories;

namespace TemplateApi.Api.Services;

/// <summary>Regras do domínio de exemplo. O controller só traduz HTTP; a regra fica aqui, testável sem Firestore.</summary>
public class ItemService(IItemRepository items, TimeProvider time)
{
    public const int ListLimit = 100;

    public async Task<IReadOnlyList<ItemResponse>> ListAsync() =>
        (await items.ListActiveAsync(ListLimit)).Select(ItemResponse.From).ToList();

    /// <exception cref="KeyNotFoundException">Não existe ou está desativado.</exception>
    public async Task<ItemResponse> GetAsync(string id)
    {
        var item = await items.GetAsync(id);
        if (item is null || !item.Active)
            throw new KeyNotFoundException("Item não encontrado.");
        return ItemResponse.From(item);
    }

    /// <exception cref="ValidationException">Nome curto demais depois de tirar os espaços.</exception>
    /// <exception cref="ConflictException">Já existe um item ativo com o mesmo nome.</exception>
    public async Task<ItemResponse> CreateAsync(ItemInput input, string actor)
    {
        var name = input.Name?.Trim() ?? string.Empty;
        if (name.Length < 2)
            throw new ValidationException(new Dictionary<string, List<string>>
            {
                ["name"] = ["O nome precisa ter de 2 a 80 caracteres."]
            });

        var key = NameKey(name);
        if (await items.FindActiveByNameKeyAsync(key) is not null)
            throw new ConflictException("Já existe um item com esse nome.");

        var item = new Item
        {
            Id = items.NewId(),
            Name = name,
            NameKey = key,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            Active = true,
            CreatedAt = Timestamp.FromDateTimeOffset(time.GetUtcNow()),
            CreatedBy = actor,
        };
        await items.CreateAsync(item);
        return ItemResponse.From(item);
    }

    /// <summary>Minúsculas, sem acento e sem espaço sobrando: "Café  Novo" e "cafe novo" são o mesmo nome.</summary>
    public static string NameKey(string name)
    {
        var decomposed = name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var letters = decomposed.Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark);
        return string.Join(' ', new string(letters.ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
