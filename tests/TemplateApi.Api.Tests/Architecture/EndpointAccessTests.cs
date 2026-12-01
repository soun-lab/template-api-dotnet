using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using TemplateApi.Api.Authorization;

namespace TemplateApi.Api.Tests.Architecture;

/// <summary>Negar por padrão: o build quebra se um endpoint entrar sem regra de acesso ou se uma escrita ficar pública.</summary>
public class EndpointAccessTests
{
    private static readonly IReadOnlyList<Type> Controllers = EndpointAccessRules.ControllersOf(typeof(Program).Assembly);

    [Fact]
    public void The_api_has_controllers()
    {
        Controllers.Should().NotBeEmpty();
    }

    [Fact]
    public void Every_endpoint_follows_the_access_rules()
    {
        EndpointAccessRules.All(Controllers).Should().BeEmpty();
    }

    [Fact]
    public void An_action_without_an_access_attribute_breaks_the_rule()
    {
        EndpointAccessRules.MissingAccessAttribute([typeof(SemRegraController)])
            .Should().ContainSingle().Which.Should().Contain("SemRegraController.Get");
    }

    [Fact]
    public void A_public_write_breaks_the_rule()
    {
        EndpointAccessRules.PublicWrite([typeof(EscritaPublicaController)])
            .Should().ContainSingle().Which.Should().Contain("EscritaPublicaController.Post");
    }

    [Fact]
    public void The_action_attribute_wins_over_the_controller_one()
    {
        var action = typeof(EscritaPublicaController).GetMethod(nameof(EscritaPublicaController.Delete))!;

        EndpointAccessRules.AccessOf(action).Should().BeOfType<AdminOnlyAttribute>();
    }

    // Controllers de mentira, privados para o MVC não os registrar.
    private sealed class SemRegraController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get() => Ok();
    }

    [PublicEndpoint]
    private sealed class EscritaPublicaController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get() => Ok();

        [HttpPost]
        public IActionResult Post() => Ok();

        [HttpDelete]
        [AdminOnly]
        public IActionResult Delete() => Ok();
    }
}
