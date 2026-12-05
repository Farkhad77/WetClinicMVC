namespace WetClinicMVC.Services.Dtos;

public record PetDto(
    int Id,
    string Name,
    string Species,
    string? Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string OwnerName);

public record CreatePetRequest(
    string Name,
    string Species,
    string? Breed,
    DateOnly BirthDate,
    decimal WeightKg);
