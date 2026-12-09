using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IAppointmentService
{
    /// <summary>
    /// Creates a "Pending" appointment. Members can only book their own pets and are subject to the
    /// spam limits. Fails with an explanation if the time is not available.
    /// </summary>
    Task<ServiceResult<AppointmentDto>> CreateAsync(CurrentUser user, CreateAppointmentRequest request);

    /// <summary>Returns the appointment only if the user may see it (owner, its veterinarian, or admin).</summary>
    Task<ServiceResult<AppointmentDto>> GetAsync(int appointmentId, CurrentUser user);

    /// <summary>Appointments the user may see (admin: all; others: their pets' or their own patients').</summary>
    Task<IReadOnlyList<AppointmentDto>> ListAsync(CurrentUser user, AppointmentStatus? status = null);

    /// <summary>Owner (or admin) cancels a pending/approved future appointment.</summary>
    Task<ServiceResult> CancelAsync(int appointmentId, CurrentUser user);

    /// <summary>Admin or the appointment's veterinarian approves a pending appointment.</summary>
    Task<ServiceResult> ApproveAsync(int appointmentId, CurrentUser user);

    /// <summary>Admin or the appointment's veterinarian rejects a pending appointment (a reason is required).</summary>
    Task<ServiceResult> RejectAsync(int appointmentId, CurrentUser user, string reason);

    /// <summary>Admin or the appointment's veterinarian completes an approved appointment and saves the examination note.</summary>
    Task<ServiceResult> CompleteAsync(int appointmentId, CurrentUser user, string examinationNote);

    /// <summary>
    /// Admin only: moves a pending/approved future appointment to another time and/or veterinarian.
    /// Uses the same availability and overlap rules as booking (the appointment does not conflict with itself).
    /// </summary>
    Task<ServiceResult> RescheduleAsync(int appointmentId, CurrentUser user, int veterinarianId, DateTime newStart);

    /// <summary>Admin only: permanently deletes an appointment (and its examination note).</summary>
    Task<ServiceResult> DeleteAsync(int appointmentId, CurrentUser user);
}
