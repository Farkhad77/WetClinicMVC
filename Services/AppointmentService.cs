using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _db;
    private readonly IAvailabilityService _availability;
    private readonly TimeProvider _clock;
    private readonly AppointmentLimitsOptions _options;

    public AppointmentService(
        ApplicationDbContext db,
        IAvailabilityService availability,
        TimeProvider clock,
        IOptions<AppointmentLimitsOptions> options)
    {
        _db = db;
        _availability = availability;
        _clock = clock;
        _options = options.Value;
    }

    private DateTime Now => _clock.GetLocalNow().DateTime;

    private static readonly Expression<Func<Appointment, AppointmentDto>> ToDto = a => new AppointmentDto(
        a.Id,
        a.PetId,
        a.Pet!.Name,
        a.Pet!.Owner!.FullName,
        a.ServiceId,
        a.Service!.Name,
        a.VeterinarianId,
        a.Veterinarian!.FullName,
        a.Veterinarian!.ClinicId,
        a.Veterinarian!.Clinic!.Name,
        a.StartTime,
        a.EndTime,
        a.DurationMinutes,
        a.Price,
        a.Status,
        a.RejectionReason,
        a.Notes,
        a.ExaminationNote != null ? a.ExaminationNote.Note : null,
        a.CreatedAt);

    // ---------------------------------------------------------------- create

    public async Task<ServiceResult<AppointmentDto>> CreateAsync(CurrentUser user, CreateAppointmentRequest request)
    {
        var start = DateTime.SpecifyKind(request.StartTime, DateTimeKind.Unspecified);
        var isAdmin = user.IsAdmin;
        var userId = user.UserId;

        // Members can only use their own pets. A foreign pet ID looks exactly like a missing one.
        var pet = await _db.Pets.AsNoTracking()
            .Where(p => p.Id == request.PetId && (isAdmin || p.OwnerId == userId))
            .Select(p => new { p.Id, p.Name })
            .FirstOrDefaultAsync();

        if (pet is null)
            return ServiceResult<AppointmentDto>.NotFound("Pet not found.");

        var service = await _db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.IsActive);

        if (service is null)
            return ServiceResult<AppointmentDto>.NotFound("Service not found.");

        if (request.Notes is { Length: > 500 })
            return ServiceResult<AppointmentDto>.Failure("Notes can be at most 500 characters.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Bookings of the same veterinarian are processed one at a time (lock is released on commit/rollback),
        // so two people cannot take the same slot at the same moment.
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({request.VeterinarianId})");

        if (!isAdmin)
        {
            var limitError = await CheckSpamLimitsAsync(userId);
            if (limitError is not null)
                return ServiceResult<AppointmentDto>.Failure(ServiceErrorKind.Conflict, limitError);
        }

        var slotCheck = await _availability.ValidateSlotAsync(request.VeterinarianId, request.ServiceId, start);
        if (!slotCheck.Succeeded)
            return ServiceResult<AppointmentDto>.From(slotCheck);

        var end = start.AddMinutes(service.DurationMinutes);
        var blocking = SlotRules.BlockingStatuses;

        var petIsBusy = await _db.Appointments.AnyAsync(a =>
            a.PetId == pet.Id
            && blocking.Contains(a.Status)
            && a.StartTime < end && start < a.EndTime);

        if (petIsBusy)
            return ServiceResult<AppointmentDto>.Conflict($"{pet.Name} already has another appointment that overlaps this time.");

        var appointment = new Appointment
        {
            PetId = pet.Id,
            ServiceId = service.Id,
            VeterinarianId = request.VeterinarianId,
            StartTime = start,
            EndTime = end,
            DurationMinutes = service.DurationMinutes, // snapshot
            Price = service.Price,                     // snapshot
            Status = AppointmentStatus.Pending,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedAt = Now
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var dto = await _db.Appointments.AsNoTracking()
            .Where(a => a.Id == appointment.Id)
            .Select(ToDto)
            .FirstAsync();

        return ServiceResult<AppointmentDto>.Success(dto);
    }

    private async Task<string?> CheckSpamLimitsAsync(string userId)
    {
        var pending = await _db.Appointments.CountAsync(a =>
            a.Pet!.OwnerId == userId && a.Status == AppointmentStatus.Pending);

        if (pending >= _options.MaxPendingPerUser)
            return $"You already have {pending} appointments waiting for approval " +
                   $"(maximum {_options.MaxPendingPerUser}). Wait for a decision or cancel one first.";

        var todayStart = Now.Date;
        var createdToday = await _db.Appointments.CountAsync(a =>
            a.Pet!.OwnerId == userId && a.CreatedAt >= todayStart);

        if (createdToday >= _options.MaxNewPerDayPerUser)
            return $"You have reached the daily limit of {_options.MaxNewPerDayPerUser} new appointments. Please try again tomorrow.";

        return null;
    }

    // ------------------------------------------------------------------ read

    public async Task<ServiceResult<AppointmentDto>> GetAsync(int appointmentId, CurrentUser user)
    {
        var dto = await VisibleTo(user)
            .Where(a => a.Id == appointmentId)
            .Select(ToDto)
            .FirstOrDefaultAsync();

        return dto is null
            ? ServiceResult<AppointmentDto>.NotFound("Appointment not found.")
            : ServiceResult<AppointmentDto>.Success(dto);
    }

    public async Task<IReadOnlyList<AppointmentDto>> ListAsync(CurrentUser user, AppointmentStatus? status = null)
    {
        var query = VisibleTo(user);
        if (status.HasValue)
        {
            var s = status.Value;
            query = query.Where(a => a.Status == s);
        }

        return await query
            .OrderByDescending(a => a.StartTime)
            .Select(ToDto)
            .ToListAsync();
    }

    /// <summary>Admin sees everything; everyone else only appointments of their own pets or their own patients.</summary>
    private IQueryable<Appointment> VisibleTo(CurrentUser user)
    {
        var query = _db.Appointments.AsNoTracking();
        if (user.IsAdmin)
            return query;

        var userId = user.UserId;
        return query.Where(a => a.Pet!.OwnerId == userId || a.Veterinarian!.UserId == userId);
    }

    // --------------------------------------------------------------- changes

    public async Task<ServiceResult> CancelAsync(int appointmentId, CurrentUser user)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null || (!user.IsAdmin && appointment.Pet!.OwnerId != user.UserId))
            return ServiceResult.NotFound("Appointment not found.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Failure($"A {appointment.Status} appointment cannot be cancelled.");

        if (appointment.StartTime <= Now)
            return ServiceResult.Failure("Past appointments cannot be cancelled.");

        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ApproveAsync(int appointmentId, CurrentUser user)
    {
        var loaded = await LoadForStaffAsync(appointmentId, user);
        if (!loaded.Succeeded)
            return loaded;

        var appointment = loaded.Value!;
        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Failure($"Only pending appointments can be approved (current status: {appointment.Status}).");

        if (appointment.StartTime <= Now)
            return ServiceResult.Failure("This appointment time has already passed.");

        appointment.Status = AppointmentStatus.Approved;
        appointment.RejectionReason = null;
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RejectAsync(int appointmentId, CurrentUser user, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return ServiceResult.Failure("A rejection reason is required.");

        reason = reason.Trim();
        if (reason.Length > 300)
            return ServiceResult.Failure("The rejection reason can be at most 300 characters.");

        var loaded = await LoadForStaffAsync(appointmentId, user);
        if (!loaded.Succeeded)
            return loaded;

        var appointment = loaded.Value!;
        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Failure($"Only pending appointments can be rejected (current status: {appointment.Status}).");

        appointment.Status = AppointmentStatus.Rejected;
        appointment.RejectionReason = reason;
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CompleteAsync(int appointmentId, CurrentUser user, string examinationNote)
    {
        if (string.IsNullOrWhiteSpace(examinationNote))
            return ServiceResult.Failure("An examination note is required.");

        examinationNote = examinationNote.Trim();
        if (examinationNote.Length > 2000)
            return ServiceResult.Failure("The examination note can be at most 2000 characters.");

        var loaded = await LoadForStaffAsync(appointmentId, user);
        if (!loaded.Succeeded)
            return loaded;

        var appointment = loaded.Value!;
        if (appointment.Status is not (AppointmentStatus.Approved or AppointmentStatus.Completed))
            return ServiceResult.Failure($"Only approved appointments can be completed (current status: {appointment.Status}).");

        if (appointment.StartTime > Now)
            return ServiceResult.Failure("An appointment cannot be completed before it starts.");

        if (appointment.ExaminationNote is null)
            appointment.ExaminationNote = new ExaminationNote { Note = examinationNote, CreatedAt = Now };
        else
            appointment.ExaminationNote.Note = examinationNote;

        appointment.Status = AppointmentStatus.Completed;
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RescheduleAsync(int appointmentId, CurrentUser user, int veterinarianId, DateTime newStart)
    {
        if (!user.IsAdmin)
            return ServiceResult.Forbidden("Only an admin can reschedule appointments.");

        var start = DateTime.SpecifyKind(newStart, DateTimeKind.Unspecified);

        var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment is null)
            return ServiceResult.NotFound("Appointment not found.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Failure($"A {appointment.Status} appointment cannot be rescheduled.");

        if (appointment.StartTime <= Now)
            return ServiceResult.Failure("Past appointments cannot be rescheduled.");

        var service = await _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == appointment.ServiceId);
        if (service is null)
            return ServiceResult.NotFound("Service not found.");

        await using var transaction = await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({veterinarianId})");

        var slotCheck = await _availability.ValidateSlotAsync(veterinarianId, appointment.ServiceId, start, appointment.Id);
        if (!slotCheck.Succeeded)
            return slotCheck;

        var end = start.AddMinutes(service.DurationMinutes);
        var blocking = SlotRules.BlockingStatuses;
        var petId = appointment.PetId;
        var ownId = appointment.Id;

        var petIsBusy = await _db.Appointments.AnyAsync(a =>
            a.Id != ownId
            && a.PetId == petId
            && blocking.Contains(a.Status)
            && a.StartTime < end && start < a.EndTime);

        if (petIsBusy)
            return ServiceResult.Conflict("The pet already has another appointment that overlaps this time.");

        appointment.VeterinarianId = veterinarianId;
        appointment.StartTime = start;
        appointment.EndTime = end;
        appointment.DurationMinutes = service.DurationMinutes;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int appointmentId, CurrentUser user)
    {
        if (!user.IsAdmin)
            return ServiceResult.Forbidden("Only an admin can delete appointments.");

        var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment is null)
            return ServiceResult.NotFound("Appointment not found.");

        _db.Appointments.Remove(appointment); // the examination note is removed with it
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>Loads a tracked appointment for approve/reject/complete: only admin or its own veterinarian.</summary>
    private async Task<ServiceResult<Appointment>> LoadForStaffAsync(int appointmentId, CurrentUser user)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Veterinarian)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        // Someone else's appointment looks exactly like a missing one.
        if (appointment is null || (!user.IsAdmin && appointment.Veterinarian!.UserId != user.UserId))
            return ServiceResult<Appointment>.NotFound("Appointment not found.");

        return ServiceResult<Appointment>.Success(appointment);
    }
}
