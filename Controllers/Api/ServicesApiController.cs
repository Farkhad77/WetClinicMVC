using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Controllers.Api;

/// <summary>Public list of the services clinics offer, with duration and price.</summary>
[Route("api/services")]
[AllowAnonymous]
public class ServicesApiController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public ServicesApiController(ICatalogService catalog) => _catalog = catalog;

    /// <summary>Active services of active clinics, optionally for one clinic.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ServiceOptionDto>>> List([FromQuery] int? clinicId)
        => Ok(await _catalog.GetActiveServicesAsync(clinicId));
}
