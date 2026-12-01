using System.Net;
using System.Text.Json;
using FluentAssertions;
using Google.Cloud.Firestore;
using TemplateApi.Api.Models;
using TemplateApi.Api.Services;
using TemplateApi.Api.Tests.Helpers;

namespace TemplateApi.Api.Tests.Api;

/// <summary>O domínio de exemplo de ponta a ponta: validação, conflito, 404 e o formato de erro único.</summary>
public class ItemsEndpointsTests
{
    private static Item Saved(string id, string name, bool active = true) => new()
    {
        Id = id,
        Name = name,
        NameKey = ItemService.NameKey(name),
        Active = active,
        CreatedAt = Timestamp.GetCurrentTimestamp(),
        CreatedBy = "seed",
    };

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    [Fact]
    public async Task Admin_creates_an_item_and_anyone_reads_it()
    {
        await using var api = await TestApi.StartAsync();

        var created = await api.SendAsync(HttpMethod.Post, "/v1/items", FakeTokenVerifier.AdminToken,
            new { name = "  Café Novo ", description = "Teste" });

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        created.Headers.Location!.ToString().Should().EndWith("/v1/items/item-001");
        var item = api.Items.All.Should().ContainSingle().Subject;
        item.Name.Should().Be("Café Novo");
        item.NameKey.Should().Be("cafe novo");
        item.CreatedBy.Should().Be("admin-1");

        var read = await api.SendAsync(HttpMethod.Get, "/v1/items/item-001");
        (await Body(read)).GetProperty("name").GetString().Should().Be("Café Novo");
    }

    [Fact]
    public async Task List_shows_only_active_items_in_name_order()
    {
        await using var api = await TestApi.StartAsync();
        api.Items.Add(Saved("b", "Bola"));
        api.Items.Add(Saved("a", "Arco"));
        api.Items.Add(Saved("c", "Caixa", active: false));

        var body = await Body(await api.SendAsync(HttpMethod.Get, "/v1/items"));

        body.EnumerateArray().Select(i => i.GetProperty("id").GetString()).Should().Equal("a", "b");
    }

    [Fact]
    public async Task Missing_or_inactive_item_is_404_with_message()
    {
        await using var api = await TestApi.StartAsync();
        api.Items.Add(Saved("c", "Caixa", active: false));

        foreach (var id in new[] { "nao-existe", "c" })
        {
            var response = await api.SendAsync(HttpMethod.Get, $"/v1/items/{id}");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Body(response)).GetProperty("message").GetString().Should().Be("Item não encontrado.");
        }
    }

    [Fact]
    public async Task Invalid_input_is_400_with_errors_per_field()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Post, "/v1/items", FakeTokenVerifier.AdminToken,
            new { name = "x", description = new string('a', 501) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await Body(response);
        body.GetProperty("message").GetString().Should().Be("A descrição pode ter até 500 caracteres.");
        body.GetProperty("errors").EnumerateObject().Select(e => e.Name).Should().BeEquivalentTo(["Description", "Name"]);
    }

    [Fact]
    public async Task Name_with_only_spaces_is_400()
    {
        await using var api = await TestApi.StartAsync();

        var response = await api.SendAsync(HttpMethod.Post, "/v1/items", FakeTokenVerifier.AdminToken, new { name = "   " });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        api.Items.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Repeated_name_is_409()
    {
        await using var api = await TestApi.StartAsync();
        api.Items.Add(Saved("a", "Café Novo"));

        var response = await api.SendAsync(HttpMethod.Post, "/v1/items", FakeTokenVerifier.AdminToken, new { name = "cafe  novo" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Body(response)).GetProperty("message").GetString().Should().Be("Já existe um item com esse nome.");
    }

    [Theory]
    [InlineData("Café", "cafe")]
    [InlineData("  Pão   de  Queijo ", "pao de queijo")]
    [InlineData("AÇÚCAR", "acucar")]
    public void Name_key_ignores_case_accents_and_extra_spaces(string name, string key)
    {
        ItemService.NameKey(name).Should().Be(key);
    }
}
