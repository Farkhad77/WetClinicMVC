using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Models;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Controllers.Api;

/// <summary>Reports. Admin only.</summary>
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsApiController : ApiControllerBase
{
    private readonly IReportService _reports;

    public ReportsApiController(IReportService reports) => _reports = reports;

    /// <summary>
    /// Number of appointments and revenue per service type.
    /// Appointments that are rejected or cancelled are not counted; revenue is the price of completed appointments.
    /// </summary>
    /// <param name="from">First day (yyyy-MM-dd), by appointment start. Optional.</param>
    /// <param name="to">Last day (yyyy-MM-dd), inclusive. Optional.</param>
    /// <param name="clinicId">Only this clinic. Optional.</param>
    [HttpGet("services")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ServiceReportDto>> Services(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? clinicId)
        => FromResult(await _reports.GetServiceReportAsync(from, to, clinicId));
}
