using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _clock;

    public PetService(ApplicationDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private static readonly Expression<Func<Pet, PetDto>> ToDto = p => new PetDto(
        p.Id, p.OwnerId, p.Name, p.Species, p.Breed, p.BirthDate, p.WeightKg, p.Owner!.FullName);

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    public async Task<IReadOnlyList<PetDto>> ListAsync(CurrentUser user)
        => await _db.Pets.AsNoTracking()
            .VisibleTo(user)
            .OrderBy(p => p.Name)
            .Select(ToDto)
            .ToListAsync();

    public async Task<ServiceResult<PetDto>> GetAsync(int petId, CurrentUser user)
    {
        var pet = await _db.Pets.AsNoTracking()
            .VisibleTo(user)
            .Where(p => p.Id == petId)
            .Select(ToDto)
            .FirstOrDefaultAsync();

        return pet is null
            ? ServiceResult<PetDto>.NotFound("Pet not found.")
            : ServiceResult<PetDto>.Success(pet);
    }

    public async Task<ServiceResult<PetDto>> CreateAsync(CurrentUser user, CreatePetRequest request)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
            return ServiceResult<PetDto>.Failure(errors);

        var pet = new Pet { OwnerId = user.UserId };
        Apply(pet, request);

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        return await GetAsync(pet.Id, user);
    }

    public async Task<ServiceResult> UpdateAsync(int petId, CurrentUser user, CreatePetRequest request)
    {
        var pet = await FindOwnedAsync(petId, user);
        if (pet is null)
            return ServiceResult.NotFound("Pet not found.");

        var errors = Validate(request);
        if (errors.Count > 0)
            return ServiceResult.Failure(errors);

        Apply(pet, request);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int petId, CurrentUser user)
    {
        var pet = await FindOwnedAsync(petId, user);
        if (pet is null)
            return ServiceResult.NotFound("Pet not found.");

        var appointments = await _db.Appointments.CountAsync(a => a.PetId == petId);
        if (appointments > 0)
            return ServiceResult.Conflict(
                $"{pet.Name} cannot be deleted: {appointments} appointment(s) belong to this pet. " +
                "Cancel or ask an admin to remove them first.");

        _db.Pets.Remove(pet); // vaccination records are removed with it
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>Tracked pet that the user owns (admin: any). A foreign ID looks exactly like a missing one.</summary>
    private async Task<Pet?> FindOwnedAsync(int petId, CurrentUser user)
    {
        var isAdmin = user.IsAdmin;
        var userId = user.UserId;
        return await _db.Pets.FirstOrDefaultAsync(p => p.Id == petId && (isAdmin || p.OwnerId == userId));
    }

    private List<string> Validate(CreatePetRequest r)
    {
        var errors = new List<string>();
        var name = r.Name?.Trim() ?? string.Empty;
        var species = r.Species?.Trim() ?? string.Empty;
        var breed = string.IsNullOrWhiteSpace(r.Breed) ? null : r.Breed.Trim();
        var today = Today;

        if (name.Length is 0 or > 60) errors.Add("Pet name is required (max 60 characters).");
        if (species.Length is 0 or > 60) errors.Add("Species is required (max 60 characters).");
        if (breed is { Length: > 60 }) errors.Add("Breed can be at most 60 characters.");
        if (r.BirthDate > today) errors.Add("Birth date cannot be in the future.");
        if (r.BirthDate < today.AddYears(-60)) errors.Add("Birth date is too far in the past.");
        if (r.WeightKg is <= 0 or > 500) errors.Add("Weight must be between 0.01 and 500 kg.");
        return errors;
    }

    private static void Apply(Pet pet, CreatePetRequest r)
    {
        pet.Name = r.Name.Trim();
        pet.Species = r.Species.Trim();
        pet.Breed = string.IsNullOrWhiteSpace(r.Breed) ? null : r.Breed.Trim();
        pet.BirthDate = r.BirthDate;
        pet.WeightKg = r.WeightKg;
    }
}
