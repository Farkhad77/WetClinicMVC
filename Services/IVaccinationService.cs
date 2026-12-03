using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IVaccinationService
{
    /// <summary>Vaccination history and upcoming/overdue doses of a pet the user may see.</summary>
    Task<ServiceResult<VaccinationScheduleDto>> GetScheduleAsync(int petId, CurrentUser user);

    /// <summary>
    /// Same, but looked up by pet name among the pets OWNED by the given user only
    /// (used by the MCP "vaccination schedule" tool: "When is Pamuk's next vaccine?").
    /// </summary>
    Task<ServiceResult<VaccinationScheduleDto>> GetScheduleByPetNameAsync(string petName, string ownerUserId);
}
