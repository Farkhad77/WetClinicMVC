namespace WetClinicMVC.Services.Dtos;

public record VaccinationDto(int Id, string VaccineName, DateOnly DateAdministered, DateOnly? NextDoseDate);

public record UpcomingVaccinationDto(string VaccineName, DateOnly DueDate, bool IsOverdue, int DaysUntilDue);

public record VaccinationScheduleDto(
    int PetId,
    string PetName,
    IReadOnlyList<VaccinationDto> History,
    IReadOnlyList<UpcomingVaccinationDto> Upcoming);

/// <summary>One vaccination record with its pet (for the edit form).</summary>
public record VaccinationRecordDto(
    int Id,
    int PetId,
    string PetName,
    string VaccineName,
    DateOnly DateAdministered,
    DateOnly? NextDoseDate);

public record SaveVaccinationRequest(string VaccineName, DateOnly DateAdministered, DateOnly? NextDoseDate);
