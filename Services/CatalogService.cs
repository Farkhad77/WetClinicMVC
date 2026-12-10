using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class CatalogService : ICatalogService
{
    private readonly ApplicationDbContext _db;

    public CatalogService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ServiceOptionDto>> GetActiveServicesAsync(int? clinicId = null)
    {
        var query = _db.Services.AsNoTracking()
            .Where(s => s.IsActive && s.Clinic!.IsActive);

        if (clinicId.HasValue)
        {
            var id = clinicId.Value;
            query = query.Where(s => s.ClinicId == id);
        }

        return await query
            .OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name)
            .Select(s => new ServiceOptionDto(
                s.Id, s.Name, s.Description, s.ClinicId, s.Clinic!.Name, s.DurationMinutes, s.Price))
            .ToListAsync();
    }
}
