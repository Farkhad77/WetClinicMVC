using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class ServiceManagementService : IServiceManagementService
{
    private readonly ApplicationDbContext _db;

    public ServiceManagementService(ApplicationDbContext db) => _db = db;

    /// <summary>Filters are applied to the entities BEFORE this projection (EF cannot filter on a constructed DTO).</summary>
    private static IQueryable<ServiceDto> Project(IQueryable<Service> services) => services
        .Select(s => new ServiceDto(
            s.Id, s.ClinicId, s.Clinic!.Name, s.Name, s.Description, s.DurationMinutes, s.Price, s.IsActive));

    public async Task<IReadOnlyList<ServiceDto>> ListAsync(int? clinicId = null)
    {
        var query = _db.Services.AsNoTracking();
        if (clinicId.HasValue)
        {
            var id = clinicId.Value;
            query = query.Where(s => s.ClinicId == id);
        }

        // Sort the entities first, then project (EF cannot sort by a property of a constructed DTO).
        return await Project(query.OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name)).ToListAsync();
    }

    public async Task<ServiceResult<ServiceDto>> GetAsync(int id)
    {
        var service = await Project(_db.Services.AsNoTracking().Where(s => s.Id == id)).FirstOrDefaultAsync();
        return service is null
            ? ServiceResult<ServiceDto>.NotFound("Service not found.")
            : ServiceResult<ServiceDto>.Success(service);
    }

    public async Task<ServiceResult<ServiceDto>> CreateAsync(SaveServiceRequest request)
    {
        var errors = Validate(request);
        if (!await _db.Clinics.AnyAsync(c => c.Id == request.ClinicId))
            errors.Add("Clinic not found.");

        if (errors.Count > 0)
            return ServiceResult<ServiceDto>.Failure(errors);

        var service = new Service { ClinicId = request.ClinicId };
        Apply(service, request);
        _db.Services.Add(service);
        await _db.SaveChangesAsync();

        return await GetAsync(service.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, SaveServiceRequest request)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
            return ServiceResult.NotFound("Service not found.");

        var errors = Validate(request);
        if (request.ClinicId != service.ClinicId)
            errors.Add("A service cannot be moved to another clinic.");

        if (errors.Count > 0)
            return ServiceResult.Failure(errors);

        Apply(service, request);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
            return ServiceResult.NotFound("Service not found.");

        var appointments = await _db.Appointments.CountAsync(a => a.ServiceId == id);
        if (appointments > 0)
            return ServiceResult.Conflict(
                $"The service cannot be deleted: {appointments} appointment(s) use it. Mark it as inactive instead.");

        _db.Services.Remove(service); // veterinarian links are removed with it
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private static List<string> Validate(SaveServiceRequest r)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Trim().Length > 100)
            errors.Add("Service name is required (max 100 characters).");
        if (r.Description is { Length: > 500 })
            errors.Add("Description can be at most 500 characters.");
        if (r.DurationMinutes is < 5 or > 480)
            errors.Add("Duration must be between 5 and 480 minutes.");
        if (r.Price is < 0 or > 100000)
            errors.Add("Price must be between 0 and 100000.");
        return errors;
    }

    private static void Apply(Service service, SaveServiceRequest r)
    {
        service.Name = r.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        service.DurationMinutes = r.DurationMinutes;
        service.Price = r.Price;
        service.IsActive = r.IsActive;
    }
}
