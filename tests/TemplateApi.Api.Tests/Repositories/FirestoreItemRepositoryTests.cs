using FluentAssertions;
using Google.Api.Gax;
using Google.Cloud.Firestore;
using TemplateApi.Api.Configuration;
using TemplateApi.Api.Models;
using TemplateApi.Api.Repositories;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Tests.Repositories;

/// <summary>Roda só com o emulador do Firestore ligado (<c>FIRESTORE_EMULATOR_HOST</c>), como no CI.</summary>
public sealed class EmulatorFactAttribute : FactAttribute
{
    public EmulatorFactAttribute()
    {
        if (!FirebaseConfig.UsingEmulator)
            Skip = "Precisa do emulador do Firestore (FIRESTORE_EMULATOR_HOST).";
    }
}

/// <summary>
/// O repositório de verdade contra o emulador. Rode com <c>npm run test:repositories</c> em <c>tests/firestore-rules</c>.
/// </summary>
public class FirestoreItemRepositoryTests
{
    private static FirestoreItemRepository NewRepository() => new(new FirestoreDbBuilder
    {
        // Um projeto por teste: o emulador separa os dados por projeto.
        ProjectId = $"demo-{Guid.NewGuid():N}"[..30],
        EmulatorDetection = EmulatorDetection.EmulatorOnly,
    }.Build());

    private static Item NewItem(string id, string name, bool active = true) => new()
    {
        Id = id,
        Name = name,
        NameKey = ItemService.NameKey(name),
        Active = active,
        CreatedAt = Timestamp.GetCurrentTimestamp(),
        CreatedBy = "teste",
    };

    [EmulatorFact]
    public async Task Creates_and_reads_back_an_item()
    {
        var repo = NewRepository();
        var id = repo.NewId();

        await repo.CreateAsync(NewItem(id, "Café Novo"));

        var saved = await repo.GetAsync(id);
        saved!.Name.Should().Be("Café Novo");
        saved.NameKey.Should().Be("cafe novo");
        (await repo.GetAsync("nao-existe")).Should().BeNull();
    }

    [EmulatorFact]
    public async Task Create_does_not_overwrite_an_existing_id()
    {
        var repo = NewRepository();
        await repo.CreateAsync(NewItem("a", "Arco"));

        var again = () => repo.CreateAsync(NewItem("a", "Outro"));

        await again.Should().ThrowAsync<Grpc.Core.RpcException>();
        (await repo.GetAsync("a"))!.Name.Should().Be("Arco");
    }

    [EmulatorFact]
    public async Task Lists_only_active_items_in_name_order()
    {
        var repo = NewRepository();
        await repo.CreateAsync(NewItem("b", "Bola"));
        await repo.CreateAsync(NewItem("a", "Arco"));
        await repo.CreateAsync(NewItem("c", "Caixa", active: false));

        var items = await repo.ListActiveAsync(10);

        items.Select(i => i.Id).Should().Equal("a", "b");
    }

    [EmulatorFact]
    public async Task Finds_only_active_items_by_name_key()
    {
        var repo = NewRepository();
        await repo.CreateAsync(NewItem("a", "Arco"));
        await repo.CreateAsync(NewItem("b", "Bola", active: false));

        (await repo.FindActiveByNameKeyAsync("arco"))!.Id.Should().Be("a");
        (await repo.FindActiveByNameKeyAsync("bola")).Should().BeNull();
    }
}
