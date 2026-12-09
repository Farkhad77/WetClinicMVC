using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _clock;

    public VaccinationService(ApplicationDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    // ------------------------------------------------------------------ schedule

    public async Task<ServiceResult<VaccinationScheduleDto>> GetScheduleAsync(int petId, CurrentUser user)
    {
        // The visibility filter is part of the query: a pet the user may not see is simply "not found".
        var pet = await _db.Pets.AsNoTracking()
            .VisibleTo(user)
            .Where(p => p.Id == petId)
            .Select(p => new { p.Id, p.Name })
            .FirstOrDefaultAsync();

        if (pet is null)
            return ServiceResult<VaccinationScheduleDto>.NotFound("Pet not found.");

        return ServiceResult<VaccinationScheduleDto>.Success(await BuildScheduleAsync(pet.Id, pet.Name));
    }

    public async Task<ServiceResult<VaccinationScheduleDto>> GetScheduleByPetNameAsync(string petName, string ownerUserId)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return ServiceResult<VaccinationScheduleDto>.Failure("Pet name is required.");

        var name = petName.Trim().ToLower();
        var pets = await _db.Pets.AsNoTracking()
            .Where(p => p.OwnerId == ownerUserId && p.Name.ToLower() == name)
            .Select(p => new { p.Id, p.Name, p.Species })
            .ToListAsync();

        if (pets.Count == 0)
            return ServiceResult<VaccinationScheduleDto>.NotFound($"You have no pet named '{petName.Trim()}'.");

        if (pets.Count > 1)
        {
            var list = string.Join(", ", pets.Select(p => $"{p.Name} ({p.Species}, id {p.Id})"));
            return ServiceResult<VaccinationScheduleDto>.Failure(
                $"You have {pets.Count} pets named '{petName.Trim()}': {list}. Please use the pet id instead.");
        }

        return ServiceResult<VaccinationScheduleDto>.Success(await BuildScheduleAsync(pets[0].Id, pets[0].Name));
    }

    private async Task<VaccinationScheduleDto> BuildScheduleAsync(int petId, string petName)
    {
        var records = await _db.VaccinationRecords.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.DateAdministered)
            .ToListAsync();

        var history = records
            .Select(v => new VaccinationDto(v.Id, v.VaccineName, v.DateAdministered, v.NextDoseDate))
            .ToList();

        var today = Today;

        // Only the latest shot of each vaccine decides what is due next
        // (an old record with a past "next dose" is not overdue if the vaccine was given again later).
        var upcoming = records
            .GroupBy(v => v.VaccineName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(v => v.DateAdministered).First())
            .Where(v => v.NextDoseDate.HasValue)
            .Select(v => new UpcomingVaccinationDto(
                v.VaccineName,
                v.NextDoseDate!.Value,
                v.NextDoseDate.Value < today,
                v.NextDoseDate.Value.DayNumber - today.DayNumber))
            .OrderBy(u => u.DueDate)
            .ToList();

        return new VaccinationScheduleDto(petId, petName, history, upcoming);
    }

    // ------------------------------------------------------------ medical records

    public async Task<bool> CanManageAsync(int petId, CurrentUser user)
        => await _db.Pets.AsNoTracking().ManageableBy(user).AnyAsync(p => p.Id == petId);

    public async Task<ServiceResult<VaccinationRecordDto>> GetRecordAsync(int recordId, CurrentUser user)
    {
        var record = await _db.VaccinationRecords.AsNoTracking()
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == recordId);

        if (record is null || !await CanManageAsync(record.PetId, user))
            return ServiceResult<VaccinationRecordDto>.NotFound("Vaccination record not found.");

        return ServiceResult<VaccinationRecordDto>.Success(new VaccinationRecordDto(
            record.Id, record.PetId, record.Pet!.Name, record.VaccineName, record.DateAdministered, record.NextDoseDate));
    }

    public async Task<ServiceResult<VaccinationRecordDto>> AddAsync(int petId, CurrentUser user, SaveVaccinationRequest request)
    {
        if (!await CanManageAsync(petId, user))
            return ServiceResult<VaccinationRecordDto>.NotFound("Pet not found.");

        var errors = Validate(request);
        if (errors.Count > 0)
            return ServiceResult<VaccinationRecordDto>.Failure(errors);

        var record = new VaccinationRecord { PetId = petId };
        Apply(record, request);
        _db.VaccinationRecords.Add(record);
        await _db.SaveChangesAsync();

        return await GetRecordAsync(record.Id, user);
    }

    public async Task<ServiceResult> UpdateAsync(int recordId, CurrentUser user, SaveVaccinationRequest request)
    {
        var record = await FindManageableAsync(recordId, user);
        if (record is null)
            return ServiceResult.NotFound("Vaccination record not found.");

        var errors = Validate(request);
        if (errors.Count > 0)
            return ServiceResult.Failure(errors);

        Apply(record, request);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int recordId, CurrentUser user)
    {
        var record = await FindManageableAsync(recordId, user);
        if (record is null)
            return ServiceResult.NotFound("Vaccination record not found.");

        _db.VaccinationRecords.Remove(record);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private async Task<VaccinationRecord?> FindManageableAsync(int recordId, CurrentUser user)
    {
        var record = await _db.VaccinationRecords.FirstOrDefaultAsync(v => v.Id == recordId);
        if (record is null || !await CanManageAsync(record.PetId, user))
            return null;
        return record;
    }

    private List<string> Validate(SaveVaccinationRequest r)
    {
        var errors = new List<string>();
        var today = Today;

        if (string.IsNullOrWhiteSpace(r.VaccineName) || r.VaccineName.Trim().Length > 100)
            errors.Add("Vaccine name is required (max 100 characters).");
        if (r.DateAdministered > today)
            errors.Add("The vaccination date cannot be in the future.");
        if (r.DateAdministered < today.AddYears(-60))
            errors.Add("The vaccination date is too far in the past.");
        if (r.NextDoseDate.HasValue && r.NextDoseDate.Value <= r.DateAdministered)
            errors.Add("The next dose date must be after the date the vaccine was given.");
        return errors;
    }

    private static void Apply(VaccinationRecord record, SaveVaccinationRequest r)
    {
        record.VaccineName = r.VaccineName.Trim();
        record.DateAdministered = r.DateAdministered;
        record.NextDoseDate = r.NextDoseDate;
    }
}
