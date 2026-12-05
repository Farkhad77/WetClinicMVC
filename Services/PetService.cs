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
        p.Id, p.Name, p.Species, p.Breed, p.BirthDate, p.WeightKg, p.Owner!.FullName);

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
        var errors = new List<string>();
        var name = request.Name?.Trim() ?? string.Empty;
        var species = request.Species?.Trim() ?? string.Empty;
        var breed = string.IsNullOrWhiteSpace(request.Breed) ? null : request.Breed.Trim();
        var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

        if (name.Length is 0 or > 60) errors.Add("Pet name is required (max 60 characters).");
        if (species.Length is 0 or > 60) errors.Add("Species is required (max 60 characters).");
        if (breed is { Length: > 60 }) errors.Add("Breed can be at most 60 characters.");
        if (request.BirthDate > today) errors.Add("Birth date cannot be in the future.");
        if (request.BirthDate < today.AddYears(-60)) errors.Add("Birth date is too far in the past.");
        if (request.WeightKg is <= 0 or > 500) errors.Add("Weight must be between 0.01 and 500 kg.");

        if (errors.Count > 0)
            return ServiceResult<PetDto>.Failure(errors);

        var pet = new Pet
        {
            OwnerId = user.UserId,
            Name = name,
            Species = species,
            Breed = breed,
            BirthDate = request.BirthDate,
            WeightKg = request.WeightKg
        };

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        return await GetAsync(pet.Id, user);
    }
}
