using Microsoft.AspNetCore.Mvc;
using TemplateApi.Api.Authorization;
using TemplateApi.Api.Models.Dtos;

namespace TemplateApi.Api.Controllers;

/// <summary>Conta logada: o app confere o token e descobre se é admin.</summary>
[ApiController]
[AuthenticatedOnly]
[Route("v1/me")]
public class MeController : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    public IActionResult Get() => Ok(MeResponse.From(CurrentUser));
}
