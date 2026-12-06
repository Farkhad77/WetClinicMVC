namespace WetClinicMVC.Services.Dtos;

// ---- Clinics ----
public record ClinicDto(
    int Id,
    string Name,
    string Address,
    string? Phone,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime,
    bool IsActive,
    int ServiceCount,
    int VeterinarianCount);

public record SaveClinicRequest(
    string Name,
    string Address,
    string? Phone,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime,
    bool IsActive);

// ---- Services offered by a clinic ----
public record ServiceDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive);

public record SaveServiceRequest(
    int ClinicId,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive);

// ---- Veterinarians ----
public record LookupDto(int Id, string Name);

public record AvailabilityDto(int Id, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);

public record VeterinarianDto(
    int Id,
    int ClinicId,
    string ClinicName,
    TimeOnly ClinicOpeningTime,
    TimeOnly ClinicClosingTime,
    string FullName,
    string? Bio,
    bool IsActive,
    string? AccountEmail,
    IReadOnlyList<LookupDto> Specialties,
    IReadOnlyList<LookupDto> Services,
    IReadOnlyList<AvailabilityDto> Availabilities);

/// <summary>AccountEmail/AccountPassword are only used when creating: they create the vet's login account.</summary>
public record SaveVeterinarianRequest(
    int ClinicId,
    string FullName,
    string? Bio,
    bool IsActive,
    IReadOnlyList<int> SpecialtyIds,
    IReadOnlyList<int> ServiceIds,
    string? AccountEmail = null,
    string? AccountPassword = null);

public record AddAvailabilityRequest(DayOfWeek Day, TimeOnly StartTime, TimeOnly EndTime);

// ---- Dashboard ----
public record AdminSummaryDto(
    int Clinics,
    int Services,
    int Veterinarians,
    int Pets,
    int PendingAppointments,
    int AppointmentsToday);
