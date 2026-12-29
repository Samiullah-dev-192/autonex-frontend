using AutoNex.Api.Auth;
using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoNex.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/inventory")]
[Authorize(Roles = Roles.Admin)]
public class InventoryController : ControllerBase
{
    private readonly InventoryService _inventory;

    public InventoryController(InventoryService inventory)
    {
        _inventory = inventory;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InventoryDtos.InventoryItemResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await _inventory.GetAllAsync(cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] InventoryDtos.InventoryItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _inventory.CreateAsync(request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] InventoryDtos.InventoryItemUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _inventory.UpdateAsync(id, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    [HttpPost("{id:guid}/purchases")]
    public async Task<IActionResult> Restock(
        Guid id,
        [FromBody] InventoryDtos.InventoryRestockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _inventory.RestockAsync(id, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : StatusCode(StatusCodes.Status201Created, result.Value);
    }
}
