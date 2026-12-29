using System.Security.Claims;
using AutoNex.Api.Auth;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AutoNex.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Customer)]
[Route("api/invoices")]
public class InvoicesController(RepairService repairs) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvoiceDtos.InvoiceResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
        {
            return Unauthorized();
        }

        var jobs = await repairs.GetCustomerJobsAsync(customerId, cancellationToken);
        var invoices = jobs
            .Where(job => job.Status != RepairStatuses.Rejected)
            .Select(job => new InvoiceDtos.InvoiceResponse(
                job.Id,
                $"INV-{job.ServiceDate:yyyyMMdd}-{job.Id.ToString("N")[..8].ToUpperInvariant()}",
                job.CustomerName,
                job.CustomerEmail,
                job.VehicleMake,
                job.VehicleModel,
                job.VehicleYear,
                job.VehicleRegistration,
                job.Service,
                job.ServiceDate,
                job.IsPriority,
                job.FinalCost,
                false,
                job.Status,
                job.Parts,
                job.ApprovalStatus == "Approved" ? job.ExtraWorkDescription : null,
                job.ApprovalStatus == "Approved" ? job.ExtraWorkAmount : null,
                job.ApprovalStatus))
            .ToList();

        return Ok(invoices);
    }
}
