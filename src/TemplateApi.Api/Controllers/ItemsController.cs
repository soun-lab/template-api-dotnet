using Microsoft.AspNetCore.Mvc;
using TemplateApi.Api.Authorization;
using TemplateApi.Api.Models.Dtos;
using TemplateApi.Api.Services;

namespace TemplateApi.Api.Controllers;

/// <summary>
/// Exemplo com as regras de acesso: leitura pública, criação só por admin.
/// Troque pelo domínio do produto (controller → service → repositório).
/// </summary>
[ApiController]
[Route("v1/items")]
public class ItemsController(ItemService items, ILogger<ItemsController> logger) : ApiControllerBase
{
    [HttpGet]
    [PublicEndpoint]
    [ProducesResponseType<IReadOnlyList<ItemResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> List() =>
        Run(async () => Ok(await items.ListAsync()), logger, "Não foi possível carregar os itens.");

    [HttpGet("{id}")]
    [PublicEndpoint]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Get(string id) =>
        Run(async () => Ok(await items.GetAsync(id)), logger, "Não foi possível carregar o item.");

    [HttpPost]
    [AdminOnly]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status201Created)]
    public Task<IActionResult> Create([FromBody] ItemInput input) =>
        Run(async () =>
        {
            var created = await items.CreateAsync(input, CurrentUser.Uid);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }, logger, "Não foi possível criar o item.");
}
