namespace WetClinicMVC.Services.Dtos;

public record ServiceOptionDto(
    int Id,
    string Name,
    string? Description,
    int ClinicId,
    string ClinicName,
    int DurationMinutes,
    decimal Price);
