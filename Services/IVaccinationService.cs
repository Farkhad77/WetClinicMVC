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

    // ---- medical records: admin, or the veterinarian who has an appointment with the pet ----

    /// <summary>True if the user may add/change/delete this pet's vaccination records.</summary>
    Task<bool> CanManageAsync(int petId, CurrentUser user);

    Task<ServiceResult<VaccinationRecordDto>> GetRecordAsync(int recordId, CurrentUser user);
    Task<ServiceResult<VaccinationRecordDto>> AddAsync(int petId, CurrentUser user, SaveVaccinationRequest request);
    Task<ServiceResult> UpdateAsync(int recordId, CurrentUser user, SaveVaccinationRequest request);
    Task<ServiceResult> DeleteAsync(int recordId, CurrentUser user);
}
