using AutoNex.Api.Auth;
using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AutoNex.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/repairs")]
public class AdminRepairsController : ControllerBase
{
    private readonly RepairService _repairs;

    public AdminRepairsController(RepairService repairs)
    {
        _repairs = repairs;
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RepairDtos.RepairJobResponse>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken,
        [FromQuery] string sortBy = "queue")
    {
        if (search?.Length > 120 || sortBy is not ("queue" or "time" or "estimate"))
        {
            return BadRequest(new { message = "Use a search up to 120 characters and sortBy queue, time, or estimate." });
        }

        return Ok(await _repairs.GetAdminJobsAsync(search, sortBy, cancellationToken));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("queue")]
    public async Task<ActionResult<IReadOnlyList<RepairDtos.RepairJobResponse>>> GetQueue(
        CancellationToken cancellationToken)
    {
        return Ok(await _repairs.GetAdminQueueAsync(cancellationToken));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("mechanics")]
    public async Task<ActionResult<IReadOnlyList<RepairDtos.MechanicResponse>>> GetMechanics(
        CancellationToken cancellationToken)
    {
        return Ok(await _repairs.GetMechanicsAsync(cancellationToken));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("mechanics")]
    public async Task<IActionResult> CreateMechanic(
        [FromBody] RepairDtos.CreateMechanicRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _repairs.CreateMechanicAsync(request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("{id:guid}/decision")]
    public async Task<IActionResult> DecideBooking(
        Guid id,
        [FromBody] RepairDtos.RepairDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _repairs.DecideBookingAsync(id, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("{id:guid}/assignment")]
    public async Task<IActionResult> AssignMechanic(
        Guid id,
        [FromBody] RepairDtos.AssignMechanicRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _repairs.AssignMechanicAsync(id, request.MechanicId, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("{id:guid}/progress")]
    public async Task<IActionResult> UpdateProgress(
        Guid id,
        [FromBody] RepairDtos.RepairProgressRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _repairs.UpdateProgressAsync(id, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("{id:guid}/extra-work")]
    public async Task<IActionResult> RequestExtraWork(
        Guid id,
        [FromBody] RepairDtos.ExtraWorkRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _repairs.RequestExtraWorkAsync(id, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }
}
