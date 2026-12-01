using System.Text.Json.Serialization;

namespace TemplateApi.Api.Models.Dtos;

/// <summary>
/// Formato único de erro da API: o app sempre lê <see cref="Message"/>. Validação de campos
/// também traz <see cref="Errors"/>, campo → mensagens.
/// </summary>
public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, string[]>? Errors { get; set; }

    public ErrorResponse(string message, IDictionary<string, string[]>? errors = null)
    {
        Message = message;
        Errors = errors;
    }
}
