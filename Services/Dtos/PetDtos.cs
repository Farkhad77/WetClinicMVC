namespace WetClinicMVC.Services.Dtos;

public record PetDto(
    int Id,
    string OwnerId,
    string Name,
    string Species,
    string? Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string OwnerName);

/// <summary>Used both to create and to update a pet.</summary>
public record CreatePetRequest(
    string Name,
    string Species,
    string? Breed,
    DateOnly BirthDate,
    decimal WeightKg);
