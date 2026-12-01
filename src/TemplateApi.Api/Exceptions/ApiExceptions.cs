namespace TemplateApi.Api.Exceptions;

/// <summary>Regra de negócio que nega a ação ao usuário autenticado → 403.</summary>
public class ForbiddenException(string message) : Exception(message);

/// <summary>Conflito com o estado atual (id já existe, nome repetido) → 409.</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>Dados inválidos, com os erros por campo → 400 no formato <c>{ message, errors }</c>.</summary>
public class ValidationException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, List<string>> errors)
        : base(errors.OrderBy(e => e.Key, StringComparer.Ordinal).SelectMany(e => e.Value).FirstOrDefault()
               ?? "Requisição inválida.")
    {
        Errors = errors.ToDictionary(e => e.Key, e => e.Value.ToArray());
    }
}
