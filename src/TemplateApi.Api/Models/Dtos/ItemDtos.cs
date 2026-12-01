using System.ComponentModel.DataAnnotations;

namespace TemplateApi.Api.Models.Dtos;

public class ItemInput
{
    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "O nome precisa ter de 2 a 80 caracteres.")]
    public string? Name { get; set; }

    [StringLength(500, ErrorMessage = "A descrição pode ter até 500 caracteres.")]
    public string? Description { get; set; }
}

public record ItemResponse(string Id, string Name, string? Description, DateTime CreatedAt)
{
    public static ItemResponse From(Item item) =>
        new(item.Id, item.Name, item.Description, item.CreatedAt.ToDateTime());
}

/// <summary>Conta dona do token. O app usa <see cref="IsAdmin"/> para mostrar a área de administração.</summary>
public record MeResponse(string Uid, string Email, bool IsAdmin)
{
    public static MeResponse From(Services.AuthenticatedUser user) => new(user.Uid, user.Email, user.IsAdmin);
}
