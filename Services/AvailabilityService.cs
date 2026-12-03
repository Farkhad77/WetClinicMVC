using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WetClinicMVC.Data;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _clock;
    private readonly AppointmentLimitsOptions _options;

    public AvailabilityService(ApplicationDbContext db, TimeProvider clock, IOptions<AppointmentLimitsOptions> options)
    {
        _db = db;
        _clock = clock;
        _options = options.Value;
    }

    /// <summary>Current clinic-local time (appointments are stored as local time).</summary>
    private DateTime Now => _clock.GetLocalNow().DateTime;

    private int Interval => Math.Max(5, _options.SlotIntervalMinutes);

    public async Task<ServiceResult<IReadOnlyList<VeterinarianSlotsDto>>> GetAvailableSlotsAsync(
        int serviceId, DateOnly date, int? veterinarianId = null)
    {
        var service = await _db.Services.AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
            return ServiceResult<IReadOnlyList<VeterinarianSlotsDto>>.NotFound("Service not found.");

        var dateError = ValidateDate(date);
        if (dateError is not null)
            return ServiceResult<IReadOnlyList<VeterinarianSlotsDto>>.Failure(dateError);

        var clinicId = service.ClinicId;
        var vetsQuery = _db.Veterinarians.AsNoTracking()
            .Where(v => v.IsActive && v.ClinicId == clinicId && v.Services.Any(s => s.Id == serviceId));

        if (veterinarianId.HasValue)
        {
            var vetId = veterinarianId.Value;
            vetsQuery = vetsQuery.Where(v => v.Id == vetId);
        }

        var dayOfWeek = date.DayOfWeek;
        var vets = await vetsQuery
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                v.Id,
                v.FullName,
                Specialties = v.Specialties.Select(sp => sp.Name).ToList(),
                Windows = v.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .Select(a => new { a.StartTime, a.EndTime })
                    .ToList()
            })
            .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var vetIds = vets.Select(v => v.Id).ToList();
        var blocking = SlotRules.BlockingStatuses;

        var booked = await _db.Appointments.AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && blocking.Contains(a.Status)
                        && a.StartTime >= dayStart && a.StartTime < dayEnd)
            .Select(a => new BookedSlot(a.VeterinarianId, a.StartTime, a.EndTime))
            .ToListAsync();

        var results = new List<VeterinarianSlotsDto>();
        foreach (var vet in vets)
        {
            var vetBooked = booked.Where(b => b.VeterinarianId == vet.Id).ToList();
            var windows = vet.Windows.Select(w => (w.StartTime, w.EndTime));

            var slots = SlotRules.BuildSlots(
                date, service.Clinic, windows, service.DurationMinutes, Interval, vetBooked, Now);

            if (slots.Count > 0)
                results.Add(new VeterinarianSlotsDto(vet.Id, vet.FullName, vet.Specialties, slots));
        }

        return ServiceResult<IReadOnlyList<VeterinarianSlotsDto>>.Success(results);
    }

    public async Task<ServiceResult> ValidateSlotAsync(
        int veterinarianId, int serviceId, DateTime startTime, int? excludeAppointmentId = null)
    {
        var start = DateTime.SpecifyKind(startTime, DateTimeKind.Unspecified);

        var service = await _db.Services.AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
            return ServiceResult.NotFound("Service not found.");

        var dayOfWeek = start.DayOfWeek;
        var vet = await _db.Veterinarians.AsNoTracking()
            .Where(v => v.Id == veterinarianId)
            .Select(v => new
            {
                v.FullName,
                v.IsActive,
                v.ClinicId,
                OffersService = v.Services.Any(s => s.Id == serviceId),
                Windows = v.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .Select(a => new { a.StartTime, a.EndTime })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (vet is null || !vet.IsActive)
            return ServiceResult.NotFound("Veterinarian not found.");

        if (vet.ClinicId != service.ClinicId)
            return ServiceResult.Failure($"{vet.FullName} does not work at the clinic that offers this service.");

        if (!vet.OffersService)
            return ServiceResult.Failure($"{vet.FullName} does not provide the '{service.Name}' service.");

        var dateError = ValidateDate(DateOnly.FromDateTime(start));
        if (dateError is not null)
            return ServiceResult.Failure(dateError);

        if (start <= Now)
            return ServiceResult.Failure("The selected time is in the past.");

        if (start.TimeOfDay.TotalMinutes % Interval != 0)
            return ServiceResult.Failure(
                $"Appointments can only start every {Interval} minutes (for example 09:00, 09:{Interval:00}).");

        var end = start.AddMinutes(service.DurationMinutes);
        if (end.Date != start.Date)
            return ServiceResult.Failure("The appointment would end after midnight.");

        var startTimeOfDay = TimeOnly.FromDateTime(start);
        var endTimeOfDay = TimeOnly.FromDateTime(end);
        var clinic = service.Clinic;

        if (startTimeOfDay < clinic.OpeningTime || endTimeOfDay > clinic.ClosingTime)
            return ServiceResult.Failure(
                $"{clinic.Name} is open {clinic.OpeningTime:HH:mm}-{clinic.ClosingTime:HH:mm}. " +
                $"A {service.DurationMinutes}-minute '{service.Name}' starting at {startTimeOfDay:HH:mm} does not fit.");

        var insideWindow = vet.Windows.Any(w => w.StartTime <= startTimeOfDay && endTimeOfDay <= w.EndTime);
        if (!insideWindow)
        {
            var hours = vet.Windows.Count == 0
                ? $"{vet.FullName} does not work on {start.DayOfWeek}s."
                : $"{vet.FullName} works on {start.DayOfWeek}s during: " +
                  string.Join(", ", vet.Windows.OrderBy(w => w.StartTime)
                      .Select(w => $"{w.StartTime:HH:mm}-{w.EndTime:HH:mm}")) + ".";

            return ServiceResult.Failure(
                $"{vet.FullName} is not available from {startTimeOfDay:HH:mm} to {endTimeOfDay:HH:mm}. {hours}");
        }

        var dayStart = start.Date;
        var dayEnd = dayStart.AddDays(1);
        var excludedId = excludeAppointmentId ?? 0;
        var blocking = SlotRules.BlockingStatuses;

        var clash = await _db.Appointments.AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId
                        && a.Id != excludedId
                        && blocking.Contains(a.Status)
                        && a.StartTime >= dayStart && a.StartTime < dayEnd
                        && a.StartTime < end && start < a.EndTime)
            .OrderBy(a => a.StartTime)
            .Select(a => new BookedSlot(a.VeterinarianId, a.StartTime, a.EndTime))
            .FirstOrDefaultAsync();

        if (clash is not null)
            return ServiceResult.Conflict(
                $"{vet.FullName} already has an appointment from {clash.Start:HH:mm} to {clash.End:HH:mm}. " +
                "Please choose another time.");

        return ServiceResult.Success();
    }

    private string? ValidateDate(DateOnly date)
    {
        var today = DateOnly.FromDateTime(Now);
        if (date < today)
            return "The date is in the past.";
        if (date > today.AddDays(_options.MaxDaysAhead))
            return $"Appointments can be booked at most {_options.MaxDaysAhead} days ahead.";
        return null;
    }
}
