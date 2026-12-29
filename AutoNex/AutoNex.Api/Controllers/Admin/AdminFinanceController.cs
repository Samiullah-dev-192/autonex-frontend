using AutoNex.Api.Auth;
using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoNex.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/finance")]
[Authorize(Roles = Roles.Admin)]
public class AdminFinanceController(FinanceService finance) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<FinanceDtos.SummaryResponse>> GetSummary(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow;
        var selectedYear = year ?? today.Year;
        var selectedMonth = month ?? today.Month;
        if (selectedYear is < 2000 or > 9998 || selectedMonth is < 1 or > 12)
        {
            return BadRequest(new { message = "Choose a valid year and month." });
        }

        return Ok(await finance.GetSummaryAsync(selectedYear, selectedMonth, cancellationToken));
    }

    [HttpPost("expenses")]
    public async Task<IActionResult> CreateExpense(
        [FromBody] FinanceDtos.ExpenseRequest request,
        CancellationToken cancellationToken)
    {
        var result = await finance.CreateExpenseAsync(request, cancellationToken);
        return result.Value is null
            ? StatusCode(result.StatusCode, new { message = result.Error })
            : StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpDelete("expenses/{id:guid}")]
    public async Task<IActionResult> DeleteExpense(Guid id, CancellationToken cancellationToken)
    {
        var result = await finance.DeleteExpenseAsync(id, cancellationToken);
        return result.Value
            ? NoContent()
            : StatusCode(result.StatusCode, new { message = result.Error });
    }
}
