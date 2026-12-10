using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IVeterinarianService
{
    Task<IReadOnlyList<VeterinarianDto>> ListAsync(int? clinicId = null);
    Task<ServiceResult<VeterinarianDto>> GetAsync(int id);
    Task<IReadOnlyList<LookupDto>> ListSpecialtiesAsync();

    // ---- public search (used by the REST API; only active veterinarians of active clinics) ----

    /// <summary>
    /// Filters with LINQ: by clinic, by specialty (name contains, case-insensitive) and/or by a service
    /// the veterinarian provides.
    /// </summary>
    Task<IReadOnlyList<VeterinarianSummaryDto>> SearchAsync(int? clinicId = null, string? specialty = null, int? serviceId = null);

    Task<ServiceResult<VeterinarianSummaryDto>> GetSummaryAsync(int id);

    /// <summary>Creates the veterinarian; with an account email it also creates the login (role: Veterinarian).</summary>
    Task<ServiceResult<VeterinarianDto>> CreateAsync(SaveVeterinarianRequest request);

    /// <summary>Updates details, specialties and provided services. The clinic cannot be changed.</summary>
    Task<ServiceResult> UpdateAsync(int id, SaveVeterinarianRequest request);

    /// <summary>Fails with a Conflict if the veterinarian has appointments (deactivate instead).</summary>
    Task<ServiceResult> DeleteAsync(int id);

    // ---- weekly working hours (repeat every week) ----
    Task<ServiceResult> AddAvailabilityAsync(int veterinarianId, AddAvailabilityRequest request);
    Task<ServiceResult> RemoveAvailabilityAsync(int veterinarianId, int availabilityId);
}
