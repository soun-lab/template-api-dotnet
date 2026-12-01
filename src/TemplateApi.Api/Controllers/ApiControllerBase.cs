using Microsoft.AspNetCore.Mvc;
using TemplateApi.Api.Exceptions;
using TemplateApi.Api.Middleware;
using TemplateApi.Api.Models.Dtos;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Controllers;

/// <summary>
/// Converte as exceções dos services no formato de erro padrão da API (<see cref="ErrorResponse"/>):
/// <see cref="ValidationException"/> e <see cref="ArgumentException"/> → 400, <see cref="ForbiddenException"/> → 403,
/// <see cref="KeyNotFoundException"/> → 404, <see cref="ConflictException"/> → 409, demais → 500 (com log).
/// </summary>
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Conta dona do token, preenchida pelo <see cref="FirebaseAuthMiddleware"/>.
    /// Só existe em endpoints que não são <c>[PublicEndpoint]</c>.
    /// </summary>
    protected AuthenticatedUser CurrentUser =>
        HttpContext.Items[FirebaseAuthMiddleware.UserKey] as AuthenticatedUser
        ?? throw new InvalidOperationException("Endpoint sem usuário autenticado.");

    /// <summary>Executa a action convertendo exceções com <see cref="HandleError"/>.</summary>
    protected async Task<IActionResult> Run(Func<Task<IActionResult>> action, ILogger logger, string fallbackMessage)
    {
        try
        {
            return await action();
        }
        catch (Exception ex)
        {
            return HandleError(ex, logger, fallbackMessage);
        }
    }

    protected IActionResult HandleError(Exception ex, ILogger logger, string fallbackMessage)
    {
        switch (ex)
        {
            case ValidationException validation:
                return BadRequest(new ErrorResponse(validation.Message, validation.Errors));
            case ArgumentException:
                return BadRequest(new ErrorResponse(ex.Message));
            case ForbiddenException:
                return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse(ex.Message));
            case KeyNotFoundException:
                return NotFound(new ErrorResponse(ex.Message));
            case ConflictException:
                return Conflict(new ErrorResponse(ex.Message));
            default:
                logger.LogError(ex, "{Message}", fallbackMessage);
                return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponse(fallbackMessage));
        }
    }
}
