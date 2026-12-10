using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Controllers.Api;

/// <summary>Pets and their vaccinations. A caller only sees their own pets (veterinarians: their patients).</summary>
[Route("api/pets")]
[Authorize]
public class PetsApiController : ApiControllerBase
{
    private readonly IPetService _pets;
    private readonly IVaccinationService _vaccinations;

    public PetsApiController(IPetService pets, IVaccinationService vaccinations)
    {
        _pets = pets;
        _vaccinations = vaccinations;
    }

    /// <summary>The pets the caller may see.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PetDto>>> List()
        => Ok(await _pets.ListAsync(Me()));

    /// <summary>One pet. Returns 404 for a pet the caller may not see.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetDto>> Get(int id)
        => FromResult(await _pets.GetAsync(id, Me()));

    /// <summary>Vaccination history and upcoming/overdue doses of a pet.</summary>
    [HttpGet("{id:int}/vaccinations")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VaccinationScheduleDto>> Vaccinations(int id)
        => FromResult(await _vaccinations.GetScheduleAsync(id, Me()));
}
