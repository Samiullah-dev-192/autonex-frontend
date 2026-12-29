using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoNex.Api.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryCatalogController(InventoryService inventory) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("catalog")]
    public async Task<ActionResult<IReadOnlyList<InventoryDtos.CatalogItemResponse>>> GetCatalog(
        CancellationToken cancellationToken)
    {
        return Ok(await inventory.GetCatalogAsync(cancellationToken));
    }
}
