using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _db;

    public ClinicService(ApplicationDbContext db) => _db = db;

    /// <summary>Filters are applied to the entities BEFORE this projection (EF cannot filter on a constructed DTO).</summary>
    private static IQueryable<ClinicDto> Project(IQueryable<Clinic> clinics) => clinics
        .Select(c => new ClinicDto(
            c.Id, c.Name, c.Address, c.Phone, c.OpeningTime, c.ClosingTime, c.IsActive,
            c.Services.Count, c.Veterinarians.Count));

    public async Task<IReadOnlyList<ClinicDto>> ListAsync()
        => await Project(_db.Clinics.AsNoTracking().OrderBy(c => c.Name)).ToListAsync();

    public async Task<ServiceResult<ClinicDto>> GetAsync(int id)
    {
        var clinic = await Project(_db.Clinics.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync();
        return clinic is null
            ? ServiceResult<ClinicDto>.NotFound("Clinic not found.")
            : ServiceResult<ClinicDto>.Success(clinic);
    }

    public async Task<ServiceResult<ClinicDto>> CreateAsync(SaveClinicRequest request)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
            return ServiceResult<ClinicDto>.Failure(errors);

        var clinic = new Clinic();
        Apply(clinic, request);
        _db.Clinics.Add(clinic);
        await _db.SaveChangesAsync();

        return await GetAsync(clinic.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, SaveClinicRequest request)
    {
        var clinic = await _db.Clinics.FirstOrDefaultAsync(c => c.Id == id);
        if (clinic is null)
            return ServiceResult.NotFound("Clinic not found.");

        var errors = Validate(request);
        if (errors.Count > 0)
            return ServiceResult.Failure(errors);

        Apply(clinic, request);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var clinic = await _db.Clinics.FirstOrDefaultAsync(c => c.Id == id);
        if (clinic is null)
            return ServiceResult.NotFound("Clinic not found.");

        var services = await _db.Services.CountAsync(s => s.ClinicId == id);
        var vets = await _db.Veterinarians.CountAsync(v => v.ClinicId == id);
        if (services > 0 || vets > 0)
            return ServiceResult.Conflict(
                $"The clinic cannot be deleted: it still has {services} service(s) and {vets} veterinarian(s). " +
                "Remove them first, or mark the clinic as inactive instead.");

        _db.Clinics.Remove(clinic);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private static List<string> Validate(SaveClinicRequest r)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Trim().Length > 100)
            errors.Add("Clinic name is required (max 100 characters).");
        if (string.IsNullOrWhiteSpace(r.Address) || r.Address.Trim().Length > 250)
            errors.Add("Address is required (max 250 characters).");
        if (r.Phone is { Length: > 30 })
            errors.Add("Phone can be at most 30 characters.");
        if (r.ClosingTime <= r.OpeningTime)
            errors.Add("Closing time must be after opening time.");
        return errors;
    }

    private static void Apply(Clinic clinic, SaveClinicRequest r)
    {
        clinic.Name = r.Name.Trim();
        clinic.Address = r.Address.Trim();
        clinic.Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        clinic.OpeningTime = r.OpeningTime;
        clinic.ClosingTime = r.ClosingTime;
        clinic.IsActive = r.IsActive;
    }
}
