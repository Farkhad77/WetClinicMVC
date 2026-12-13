using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private IQueryable<Veterinarian> Query() => _db.Veterinarians.AsNoTracking()
        .Include(v => v.Clinic)
        .Include(v => v.User)
        .Include(v => v.Specialties)
        .Include(v => v.Services)
        .Include(v => v.Availabilities)
        .AsSplitQuery();

    private static VeterinarianDto ToDto(Veterinarian v) => new(
        v.Id,
        v.ClinicId,
        v.Clinic!.Name,
        v.Clinic.OpeningTime,
        v.Clinic.ClosingTime,
        v.FullName,
        v.Bio,
        v.IsActive,
        v.User?.Email,
        v.Specialties.OrderBy(s => s.Name).Select(s => new LookupDto(s.Id, s.Name)).ToList(),
        v.Services.OrderBy(s => s.Name).Select(s => new LookupDto(s.Id, s.Name)).ToList(),
        v.Availabilities
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(a => new AvailabilityDto(a.Id, a.DayOfWeek, a.StartTime, a.EndTime))
            .ToList());

    // ------------------------------------------------------------------ read

    public async Task<IReadOnlyList<VeterinarianDto>> ListAsync(int? clinicId = null)
    {
        var query = Query();
        if (clinicId.HasValue)
        {
            var id = clinicId.Value;
            query = query.Where(v => v.ClinicId == id);
        }

        var vets = await query.OrderBy(v => v.Clinic!.Name).ThenBy(v => v.FullName).ToListAsync();
        return vets.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<VeterinarianDto>> GetAsync(int id)
    {
        var vet = await Query().FirstOrDefaultAsync(v => v.Id == id);
        return vet is null
            ? ServiceResult<VeterinarianDto>.NotFound("Veterinarian not found.")
            : ServiceResult<VeterinarianDto>.Success(ToDto(vet));
    }

    public async Task<IReadOnlyList<VeterinarianSummaryDto>> SearchAsync(
        int? clinicId = null, string? specialty = null, int? serviceId = null)
    {
        var query = _db.Veterinarians.AsNoTracking()
            .Where(v => v.IsActive && v.Clinic!.IsActive);

        if (clinicId.HasValue)
        {
            var id = clinicId.Value;
            query = query.Where(v => v.ClinicId == id);
        }

        if (serviceId.HasValue)
        {
            var id = serviceId.Value;
            query = query.Where(v => v.Services.Any(s => s.Id == id));
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var term = specialty.Trim().ToLower();
            query = query.Where(v => v.Specialties.Any(s => s.Name.ToLower().Contains(term)));
        }

        return await ProjectSummaries(query.OrderBy(v => v.FullName)).ToListAsync();
    }

    public async Task<ServiceResult<VeterinarianSummaryDto>> GetSummaryAsync(int id)
    {
        var vet = await ProjectSummaries(
                _db.Veterinarians.AsNoTracking().Where(v => v.Id == id && v.IsActive && v.Clinic!.IsActive))
            .FirstOrDefaultAsync();

        return vet is null
            ? ServiceResult<VeterinarianSummaryDto>.NotFound("Veterinarian not found.")
            : ServiceResult<VeterinarianSummaryDto>.Success(vet);
    }

    private static IQueryable<VeterinarianSummaryDto> ProjectSummaries(IQueryable<Veterinarian> query)
        => query.Select(v => new VeterinarianSummaryDto(
            v.Id,
            v.FullName,
            v.ClinicId,
            v.Clinic!.Name,
            v.Bio,
            v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            v.Services.OrderBy(s => s.Name).Select(s => new LookupDto(s.Id, s.Name)).ToList()));

    public async Task<IReadOnlyList<LookupDto>> ListSpecialtiesAsync()
        => await _db.Specialties.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new LookupDto(s.Id, s.Name))
            .ToListAsync();

    // ---------------------------------------------------------------- create

    public async Task<ServiceResult<VeterinarianDto>> CreateAsync(SaveVeterinarianRequest request)
    {
        var errors = ValidateBasics(request);

        var clinicExists = await _db.Clinics.AnyAsync(c => c.Id == request.ClinicId);
        if (!clinicExists)
            errors.Add("Clinic not found.");

        var email = request.AccountEmail?.Trim();
        var wantsAccount = !string.IsNullOrEmpty(email);
        if (wantsAccount)
        {
            if (!new EmailAddressAttribute().IsValid(email))
                errors.Add("The account email is not a valid email address.");
            else if (await _userManager.FindByEmailAsync(email!) is not null)
                errors.Add("An account with this email already exists.");

            if (string.IsNullOrEmpty(request.AccountPassword) || request.AccountPassword.Length < 3)
                errors.Add("A password (at least 3 characters) is required to create the login account.");
        }

        var relations = await LoadRelationsAsync(request);
        errors.AddRange(relations.Errors);

        if (errors.Count > 0)
            return ServiceResult<VeterinarianDto>.Failure(errors);

        ApplicationUser? user = null;
        if (wantsAccount)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = request.FullName.Trim()
            };

            var created = await _userManager.CreateAsync(user, request.AccountPassword!);
            if (!created.Succeeded)
                return ServiceResult<VeterinarianDto>.Failure(created.Errors.Select(e => e.Description));

            await _userManager.AddToRoleAsync(user, Roles.Veterinarian);
        }

        try
        {
            var vet = new Veterinarian { ClinicId = request.ClinicId, UserId = user?.Id };
            Apply(vet, request, relations);
            _db.Veterinarians.Add(vet);
            await _db.SaveChangesAsync();

            return await GetAsync(vet.Id);
        }
        catch
        {
            if (user is not null)
                await _userManager.DeleteAsync(user); // do not leave a login without a veterinarian
            throw;
        }
    }

    // ---------------------------------------------------------------- update

    public async Task<ServiceResult> UpdateAsync(int id, SaveVeterinarianRequest request)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return ServiceResult.NotFound("Veterinarian not found.");

        var errors = ValidateBasics(request);
        if (request.ClinicId != vet.ClinicId)
            errors.Add("A veterinarian cannot be moved to another clinic.");

        var relations = await LoadRelationsAsync(request);
        errors.AddRange(relations.Errors);

        if (errors.Count > 0)
            return ServiceResult.Failure(errors);

        Apply(vet, request, relations);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // ---------------------------------------------------------------- delete

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var vet = await _db.Veterinarians.FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
            return ServiceResult.NotFound("Veterinarian not found.");

        var appointments = await _db.Appointments.CountAsync(a => a.VeterinarianId == id);
        if (appointments > 0)
            return ServiceResult.Conflict(
                $"The veterinarian cannot be deleted: {appointments} appointment(s) belong to them. Mark them as inactive instead.");

        var userId = vet.UserId;
        _db.Veterinarians.Remove(vet); // working hours and links are removed with it
        await _db.SaveChangesAsync();

        // Also remove the login account (best effort).
        if (userId is not null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null && await _userManager.IsInRoleAsync(user, Roles.Veterinarian))
                await _userManager.DeleteAsync(user);
        }

        return ServiceResult.Success();
    }

    // ----------------------------------------------------- weekly availability

    public async Task<ServiceResult> AddAvailabilityAsync(int veterinarianId, AddAvailabilityRequest request)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null)
            return ServiceResult.NotFound("Veterinarian not found.");

        if (request.EndTime <= request.StartTime)
            return ServiceResult.Failure("The end time must be after the start time.");

        var clinic = vet.Clinic!;
        if (request.StartTime < clinic.OpeningTime || request.EndTime > clinic.ClosingTime)
            return ServiceResult.Failure(
                $"{clinic.Name} is open {clinic.OpeningTime:HH:mm}-{clinic.ClosingTime:HH:mm}. " +
                "Working hours must be inside the clinic's opening hours.");

        var overlaps = vet.Availabilities.Any(a =>
            a.DayOfWeek == request.Day && request.StartTime < a.EndTime && a.StartTime < request.EndTime);
        if (overlaps)
            return ServiceResult.Conflict($"This overlaps an existing working window on {request.Day}.");

        vet.Availabilities.Add(new VeterinarianAvailability
        {
            DayOfWeek = request.Day,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        });

        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAvailabilityAsync(int veterinarianId, int availabilityId)
    {
        var window = await _db.VeterinarianAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);

        if (window is null)
            return ServiceResult.NotFound("Working window not found.");

        _db.VeterinarianAvailabilities.Remove(window);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // --------------------------------------------------------------- helpers

    private static List<string> ValidateBasics(SaveVeterinarianRequest r)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(r.FullName) || r.FullName.Trim().Length > 100)
            errors.Add("Full name is required (max 100 characters).");
        if (r.Bio is { Length: > 500 })
            errors.Add("Bio can be at most 500 characters.");
        return errors;
    }

    private sealed record Relations(List<Specialty> Specialties, List<Service> Services, List<string> Errors);

    /// <summary>Loads the chosen specialties/services and checks they exist and the services belong to the clinic.</summary>
    private async Task<Relations> LoadRelationsAsync(SaveVeterinarianRequest r)
    {
        var errors = new List<string>();

        var specialtyIds = r.SpecialtyIds.Distinct().ToList();
        var specialties = await _db.Specialties.Where(s => specialtyIds.Contains(s.Id)).ToListAsync();
        if (specialties.Count != specialtyIds.Count)
            errors.Add("One of the selected specialties does not exist.");

        var serviceIds = r.ServiceIds.Distinct().ToList();
        var services = await _db.Services.Where(s => serviceIds.Contains(s.Id)).ToListAsync();
        if (services.Count != serviceIds.Count)
            errors.Add("One of the selected services does not exist.");
        else if (services.Any(s => s.ClinicId != r.ClinicId))
            errors.Add("A veterinarian can only provide services of their own clinic.");

        return new Relations(specialties, services, errors);
    }

    private static void Apply(Veterinarian vet, SaveVeterinarianRequest r, Relations relations)
    {
        vet.FullName = r.FullName.Trim();
        vet.Bio = string.IsNullOrWhiteSpace(r.Bio) ? null : r.Bio.Trim();
        vet.IsActive = r.IsActive;

        vet.Specialties.Clear();
        foreach (var specialty in relations.Specialties)
            vet.Specialties.Add(specialty);

        vet.Services.Clear();
        foreach (var service in relations.Services)
            vet.Services.Add(service);
    }
}
