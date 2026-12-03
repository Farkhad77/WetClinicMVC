namespace WetClinicMVC.Services.Dtos;

public record VaccinationDto(int Id, string VaccineName, DateOnly DateAdministered, DateOnly? NextDoseDate);

public record UpcomingVaccinationDto(string VaccineName, DateOnly DueDate, bool IsOverdue, int DaysUntilDue);

public record VaccinationScheduleDto(
    int PetId,
    string PetName,
    IReadOnlyList<VaccinationDto> History,
    IReadOnlyList<UpcomingVaccinationDto> Upcoming);
