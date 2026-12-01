using System.Text.Json;
using TemplateApi.Api.Exceptions;
using TemplateApi.Api.Models.Dtos;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Configuration;

/// <summary>
/// <c>dotnet run --project src/TemplateApi.Api -- --seed</c>: carrega os dados iniciais de <c>Data/seed/</c>
/// pelo mesmo serviço dos endpoints, com as mesmas validações. Pode rodar de novo: o que já existe é pulado.
/// Não roda em produção.
/// </summary>
public static class SeedCommand
{
    public const string Argument = "--seed";
    public const string Actor = "seed";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static string SeedPath(string file) => Path.Combine(AppContext.BaseDirectory, "Data", "seed", file);

    public static List<ItemInput> LoadItems() =>
        JsonSerializer.Deserialize<List<ItemInput>>(File.ReadAllText(SeedPath("items.json")), JsonOptions)!;

    public static async Task RunAsync(IServiceProvider services, IHostEnvironment environment, ILogger logger)
    {
        if (environment.IsProduction())
        {
            logger.LogError("--seed não roda em produção.");
            return;
        }

        using var scope = services.CreateScope();
        var items = scope.ServiceProvider.GetRequiredService<ItemService>();

        int created = 0, skipped = 0;
        foreach (var input in LoadItems())
        {
            try
            {
                await items.CreateAsync(input, Actor);
                created++;
            }
            catch (ConflictException)
            {
                skipped++;
            }
        }

        logger.LogInformation("Seed: {Created} itens criados, {Skipped} já existiam.", created, skipped);
    }
}
