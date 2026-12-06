using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

/// <summary>CRUD for the services a clinic offers (examination, vaccination, ...) with their duration and price.</summary>
public interface IServiceManagementService
{
    Task<IReadOnlyList<ServiceDto>> ListAsync(int? clinicId = null);
    Task<ServiceResult<ServiceDto>> GetAsync(int id);
    Task<ServiceResult<ServiceDto>> CreateAsync(SaveServiceRequest request);

    /// <summary>The clinic of an existing service cannot be changed.</summary>
    Task<ServiceResult> UpdateAsync(int id, SaveServiceRequest request);

    /// <summary>Fails with a Conflict if appointments use the service (deactivate it instead).</summary>
    Task<ServiceResult> DeleteAsync(int id);
}
