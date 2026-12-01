using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using TemplateApi.Api.Configuration;

namespace TemplateApi.Api.Tests.Configuration;

public class SeedCommandTests
{
    [Fact]
    public void Seed_items_pass_the_same_validation_as_the_endpoint()
    {
        var items = SeedCommand.LoadItems();

        items.Should().NotBeEmpty();
        foreach (var item in items)
        {
            var errors = new List<ValidationResult>();
            Validator.TryValidateObject(item, new ValidationContext(item), errors, validateAllProperties: true)
                .Should().BeTrue(string.Join("; ", errors.Select(e => e.ErrorMessage)));
        }
    }
}

public class GrantAdminCommandTests
{
    [Fact]
    public void Parses_the_email_after_the_argument()
    {
        GrantAdminCommand.ParseEmail(["--grant-admin", "pessoa@exemplo.com"]).Should().Be("pessoa@exemplo.com");
        GrantAdminCommand.ParseEmail(["--seed"]).Should().BeNull();
        FluentActions.Invoking(() => GrantAdminCommand.ParseEmail(["--grant-admin"])).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => GrantAdminCommand.ParseEmail(["--grant-admin", "--seed"])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Adds_the_admin_claim_keeping_the_others()
    {
        var claims = GrantAdminCommand.WithAdmin(new Dictionary<string, object> { ["outra"] = "x" });

        claims.Should().BeEquivalentTo(new Dictionary<string, object> { ["outra"] = "x", ["admin"] = true });
    }
}
