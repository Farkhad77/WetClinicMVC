using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Controllers.Api;

/// <summary>Public read-only information about veterinarians and their free times.</summary>
[Route("api/veterinarians")]
[AllowAnonymous]
public class VeterinariansApiController : ApiControllerBase
{
    private readonly IVeterinarianService _vets;
    private readonly IAvailabilityService _availability;

    public VeterinariansApiController(IVeterinarianService vets, IAvailabilityService availability)
    {
        _vets = vets;
        _availability = availability;
    }

    /// <summary>Lists active veterinarians, optionally filtered by clinic, specialty or provided service.</summary>
    /// <param name="clinicId">Only veterinarians of this clinic.</param>
    /// <param name="specialty">Part of a specialty name, e.g. "surg" finds Surgery.</param>
    /// <param name="serviceId">Only veterinarians who provide this service.</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VeterinarianSummaryDto>>> List(
        [FromQuery] int? clinicId, [FromQuery] string? specialty, [FromQuery] int? serviceId)
        => Ok(await _vets.SearchAsync(clinicId, specialty, serviceId));

    /// <summary>One veterinarian.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianSummaryDto>> Get(int id)
        => FromResult(await _vets.GetSummaryAsync(id));

    /// <summary>
    /// Veterinarians who are free on a given date for the chosen service, with their free start times.
    /// The service length, the weekly working hours, the clinic's opening hours and existing appointments are all taken into account.
    /// </summary>
    /// <param name="serviceId">The service to book.</param>
    /// <param name="date">The day, as yyyy-MM-dd.</param>
    /// <param name="veterinarianId">Optional: only this veterinarian.</param>
    [HttpGet("available")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<VeterinarianSlotsDto>>> Available(
        [FromQuery] int serviceId, [FromQuery] DateOnly date, [FromQuery] int? veterinarianId)
        => FromResult(await _availability.GetAvailableSlotsAsync(serviceId, date, veterinarianId));
}
