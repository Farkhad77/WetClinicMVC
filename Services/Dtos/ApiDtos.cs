namespace WetClinicMVC.Services.Dtos;

/// <summary>Public view of a veterinarian (no login email or other private data).</summary>
public record VeterinarianSummaryDto(
    int Id,
    string FullName,
    int ClinicId,
    string ClinicName,
    string? Bio,
    IReadOnlyList<string> Specialties,
    IReadOnlyList<LookupDto> Services);

/// <summary>One row of the service report: appointments and revenue of one service type.</summary>
public record ServiceReportRowDto(
    string ServiceName,
    int AppointmentCount,
    int CompletedCount,
    decimal Revenue);

public record ServiceReportDto(
    DateOnly? From,
    DateOnly? To,
    int? ClinicId,
    int TotalAppointments,
    int TotalCompleted,
    decimal TotalRevenue,
    IReadOnlyList<ServiceReportRowDto> Rows);
