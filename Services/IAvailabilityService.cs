using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IAvailabilityService
{
    /// <summary>
    /// Free start times of one day for a service, grouped by veterinarian
    /// (only veterinarians of the service's clinic who provide this service and have at least one free slot).
    /// </summary>
    Task<ServiceResult<IReadOnlyList<VeterinarianSlotsDto>>> GetAvailableSlotsAsync(
        int serviceId, DateOnly date, int? veterinarianId = null);

    /// <summary>
    /// Checks one concrete booking time. On failure the error explains the exact reason
    /// (outside working hours, overlaps another appointment, vet does not offer the service, ...).
    /// Pass <paramref name="excludeAppointmentId"/> when rescheduling so an appointment does not conflict with itself.
    /// </summary>
    Task<ServiceResult> ValidateSlotAsync(
        int veterinarianId, int serviceId, DateTime startTime, int? excludeAppointmentId = null);
}
