using System.Text.Json;
using FluentAssertions;
using TemplateApi.Api.Configuration;

namespace TemplateApi.Api.Tests.Architecture;

/// <summary>
/// Confere o contrato versionado em <c>openapi/TemplateApi.Api.json</c>. Que ele bate com o código, quem garante
/// é o CI (o build regenera e falha no diff); aqui ficam as regras que o contrato precisa sempre ter.
/// </summary>
public class OpenApiContractTests
{
    private const string FileName = "TemplateApi.Api.json";

    private static readonly JsonElement Document = Load();

    private static JsonElement Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "openapi", FileName)))
            dir = dir.Parent;

        dir.Should().NotBeNull($"openapi/{FileName} precisa existir na raiz do repositório");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "openapi", FileName)));
        return doc.RootElement.Clone();
    }

    private static JsonElement Operation(string path, string verb) =>
        Document.GetProperty("paths").GetProperty(path).GetProperty(verb);

    [Fact]
    public void Contract_is_v1()
    {
        Document.GetProperty("info").GetProperty("version").GetString().Should().Be("v1");
        Document.GetProperty("info").GetProperty("title").GetString().Should().Be(OpenApiConfig.Title);
    }

    [Fact]
    public void Bearer_scheme_is_declared()
    {
        var scheme = Document.GetProperty("components").GetProperty("securitySchemes").GetProperty(OpenApiConfig.BearerScheme);

        scheme.GetProperty("type").GetString().Should().Be("http");
        scheme.GetProperty("scheme").GetString().Should().Be("bearer");
    }

    [Theory]
    [InlineData("/v1/items", "get")]
    [InlineData("/v1/items/{id}", "get")]
    public void Public_routes_do_not_require_a_token(string path, string verb)
    {
        Operation(path, verb).TryGetProperty("security", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("/v1/items", "post")]
    [InlineData("/v1/me", "get")]
    public void Protected_routes_require_bearer(string path, string verb)
    {
        Operation(path, verb).GetProperty("security")[0]
            .TryGetProperty(OpenApiConfig.BearerScheme, out _).Should().BeTrue();
    }

    [Fact]
    public void Success_responses_describe_their_body()
    {
        var created = Operation("/v1/items", "post").GetProperty("responses").GetProperty("201");

        created.GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString()
            .Should().EndWith("/ItemResponse");
    }

    [Fact]
    public void Errors_use_the_single_error_shape()
    {
        var notFound = Operation("/v1/items/{id}", "get").GetProperty("responses").GetProperty("404");

        notFound.GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString()
            .Should().EndWith("/ErrorResponse");
        Document.GetProperty("components").GetProperty("schemas").GetProperty("ErrorResponse")
            .GetProperty("properties").TryGetProperty("errors", out _).Should().BeTrue();
    }
}
