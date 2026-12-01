using TemplateApi.Api.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TemplateApi.Api.Configuration;

/// <summary>
/// Validação automática do <c>[ApiController]</c> (DataAnnotations em <c>[FromQuery]</c>/<c>[FromBody]</c>)
/// responde no mesmo formato dos services, <c>{ message, errors }</c>, em vez de ProblemDetails.
/// </summary>
public static class ApiErrorsConfig
{
    internal const string FallbackMessage = "Requisição inválida.";

    public static IServiceCollection AddApiErrors(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context => InvalidModelState(context.ModelState));

        return services;
    }

    internal static BadRequestObjectResult InvalidModelState(ModelStateDictionary modelState)
    {
        // Ordem por campo: o ModelStateDictionary não guarda a ordem de inserção, e a "message" precisa ser previsível.
        var errors = modelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(Describe).ToArray());

        // A primeira mensagem (do primeiro campo em ordem alfabética) vai em "message" para o app mostrar
        // sem precisar ler "errors".
        var message = errors.Values.SelectMany(m => m).FirstOrDefault(m => m != FallbackMessage) ?? FallbackMessage;

        return new BadRequestObjectResult(new ErrorResponse(message, errors));
    }

    // Erro sem mensagem (só a exceção) ganha um texto padrão. Os erros de conversão do próprio ASP.NET
    // (ex.: texto num campo inteiro) já vêm com mensagem, em inglês.
    private static string Describe(ModelError error) =>
        string.IsNullOrWhiteSpace(error.ErrorMessage) ? FallbackMessage : error.ErrorMessage;
}
