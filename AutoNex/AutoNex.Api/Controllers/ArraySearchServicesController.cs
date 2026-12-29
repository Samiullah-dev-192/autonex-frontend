using Microsoft.AspNetCore.Mvc;
using AutoNex.Api.Models;
using AutoNex.Api.Services;

namespace AutoNex.Api.Controllers;

[ApiController]
[Route("api/services")]
public class ServicesController : ControllerBase
{
    [HttpGet("catalog")]
    public ActionResult<IReadOnlyList<ServiceItem>> GetCatalog()
    {
        return Ok(ServiceCatalog.GetAll());
    }
}
