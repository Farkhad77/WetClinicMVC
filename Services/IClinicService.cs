using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IClinicService
{
    Task<IReadOnlyList<ClinicDto>> ListAsync();
    Task<ServiceResult<ClinicDto>> GetAsync(int id);
    Task<ServiceResult<ClinicDto>> CreateAsync(SaveClinicRequest request);
    Task<ServiceResult> UpdateAsync(int id, SaveClinicRequest request);

    /// <summary>Fails with a Conflict if the clinic still has services or veterinarians.</summary>
    Task<ServiceResult> DeleteAsync(int id);
}
