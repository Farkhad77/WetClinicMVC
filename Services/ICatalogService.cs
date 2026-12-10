using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface ICatalogService
{
    /// <summary>
    /// All active services of all active clinics (ordered by clinic, then name) for the booking form and the API.
    /// Optionally only one clinic's services.
    /// </summary>
    Task<IReadOnlyList<ServiceOptionDto>> GetActiveServicesAsync(int? clinicId = null);
}
