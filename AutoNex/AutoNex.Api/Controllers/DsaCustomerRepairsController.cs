using System.Security.Claims;
using AutoNex.Api.Auth;
using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AutoNex.Api.Controllers;

[ApiController]
[Route("api/repairs")]
public class RepairsController : ControllerBase
{
    private readonly RepairService _repairs;

    public RepairsController(RepairService repairs)
    {
        _repairs = repairs;
    }

    [Authorize(Roles = Roles.Customer)]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] RepairDtos.CreateRepairRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCustomerId(out var customerId))
        {
            return Unauthorized();
        }

        var result = await _repairs.CreateAsync(customerId, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [Authorize(Roles = Roles.Customer)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RepairDtos.RepairJobResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        if (!TryGetCustomerId(out var customerId))
        {
            return Unauthorized();
        }

        return Ok(await _repairs.GetCustomerJobsAsync(customerId, cancellationToken));
    }

    [Authorize(Roles = Roles.Customer)]
    [HttpGet("availability")]
    public async Task<ActionResult<IReadOnlyList<DateTime>>> GetAvailability(
        CancellationToken cancellationToken)
    {
        if (!TryGetCustomerId(out _))
        {
            return Unauthorized();
        }

        return Ok(await _repairs.GetUnavailableSlotsAsync(cancellationToken));
    }

    [Authorize(Roles = Roles.Customer)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCustomerId(out var customerId))
        {
            return Unauthorized();
        }

        var result = await _repairs.GetCustomerJobAsync(customerId, id, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    [Authorize(Roles = Roles.Customer)]
    [HttpPost("{id:guid}/approval")]
    public async Task<IActionResult> DecideExtraWork(
        Guid id,
        [FromBody] RepairDtos.ApprovalDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCustomerId(out var customerId))
        {
            return Unauthorized();
        }

        var result = await _repairs.DecideExtraWorkAsync(customerId, id, request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : Ok(result.Value);
    }

    private bool TryGetCustomerId(out Guid customerId)
    {
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out customerId);
    }
}
