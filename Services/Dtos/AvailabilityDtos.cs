namespace WetClinicMVC.Services.Dtos;

public record SlotDto(DateTime Start, DateTime End);

public record VeterinarianSlotsDto(
    int VeterinarianId,
    string VeterinarianName,
    IReadOnlyList<string> Specialties,
    IReadOnlyList<SlotDto> Slots);
