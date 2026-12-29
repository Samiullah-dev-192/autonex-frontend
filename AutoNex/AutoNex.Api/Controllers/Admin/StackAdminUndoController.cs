using AutoNex.Api.Auth;
using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoNex.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/undo")]
[Authorize(Roles = Roles.Admin)]
public sealed class AdminUndoController(UndoService undo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UndoDtos.UndoStateResponse>> GetState(CancellationToken cancellationToken)
    {
        return Ok(await undo.GetStateAsync(cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> UndoLatest(CancellationToken cancellationToken)
    {
        var result = await undo.UndoLatestAsync(cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }
}
