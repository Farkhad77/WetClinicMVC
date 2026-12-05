using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IPetService
{
    /// <summary>Pets the user may see (admin: all; others: own pets, plus a veterinarian's patients).</summary>
    Task<IReadOnlyList<PetDto>> ListAsync(CurrentUser user);

    Task<ServiceResult<PetDto>> GetAsync(int petId, CurrentUser user);

    /// <summary>Creates a pet owned by the calling user.</summary>
    Task<ServiceResult<PetDto>> CreateAsync(CurrentUser user, CreatePetRequest request);
}
