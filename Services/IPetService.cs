using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IPetService
{
    /// <summary>Pets the user may see (admin: all; others: own pets, plus a veterinarian's patients).</summary>
    Task<IReadOnlyList<PetDto>> ListAsync(CurrentUser user);

    Task<ServiceResult<PetDto>> GetAsync(int petId, CurrentUser user);

    /// <summary>Creates a pet owned by the calling user.</summary>
    Task<ServiceResult<PetDto>> CreateAsync(CurrentUser user, CreatePetRequest request);

    /// <summary>Only the owner or an admin can change a pet.</summary>
    Task<ServiceResult> UpdateAsync(int petId, CurrentUser user, CreatePetRequest request);

    /// <summary>Only the owner or an admin. Fails with a Conflict while the pet has appointments.</summary>
    Task<ServiceResult> DeleteAsync(int petId, CurrentUser user);
}
