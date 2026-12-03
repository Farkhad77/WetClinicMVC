using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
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

        var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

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
}
