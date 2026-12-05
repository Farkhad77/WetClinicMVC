using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface ICatalogService
{
    /// <summary>All active services of all active clinics (ordered by clinic, then name) for the booking form.</summary>
    Task<IReadOnlyList<ServiceOptionDto>> GetActiveServicesAsync();
}
