using WetClinicMVC.Models;

namespace WetClinicMVC.Services.Dtos;

public record CreateAppointmentRequest(
    int PetId,
    int ServiceId,
    int VeterinarianId,
    DateTime StartTime,
    string? Notes = null);

public record AppointmentDto(
    int Id,
    int PetId,
    string PetName,
    string OwnerName,
    int ServiceId,
    string ServiceName,
    int VeterinarianId,
    string VeterinarianName,
    int ClinicId,
    string ClinicName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? RejectionReason,
    string? Notes,
    string? ExaminationNote,
    DateTime CreatedAt);
