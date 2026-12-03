using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

/// <summary>An existing appointment that blocks a time range for a veterinarian.</summary>
internal sealed record BookedSlot(int VeterinarianId, DateTime Start, DateTime End);

/// <summary>Pure (database-free) slot arithmetic shared by the availability and appointment services.</summary>
internal static class SlotRules
{
    /// <summary>Only these statuses occupy a time slot. Rejected/cancelled/completed ones free it (or are in the past).</summary>
    public static readonly AppointmentStatus[] BlockingStatuses =
    {
        AppointmentStatus.Pending,
        AppointmentStatus.Approved
    };

    public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        => startA < endB && startB < endA;

    /// <summary>Rounds a time up to the next multiple of the interval (09:10 with 30 min -> 09:30).</summary>
    public static DateTime RoundUp(DateTime value, int intervalMinutes)
    {
        var minutes = value.TimeOfDay.TotalMinutes;
        var rounded = (int)Math.Ceiling(minutes / intervalMinutes) * intervalMinutes;
        return value.Date.AddMinutes(rounded);
    }

    /// <summary>
    /// All free start times for one veterinarian on one day: inside the vet's weekly window AND the clinic's
    /// opening hours, on the interval grid, long enough for the service, not in the past, not overlapping
    /// an existing appointment.
    /// </summary>
    public static List<SlotDto> BuildSlots(
        DateOnly date,
        Clinic clinic,
        IEnumerable<(TimeOnly Start, TimeOnly End)> windows,
        int durationMinutes,
        int intervalMinutes,
        IReadOnlyCollection<BookedSlot> booked,
        DateTime now)
    {
        var starts = new SortedSet<DateTime>();
        var duration = TimeSpan.FromMinutes(durationMinutes);

        foreach (var window in windows)
        {
            var from = date.ToDateTime(window.Start > clinic.OpeningTime ? window.Start : clinic.OpeningTime);
            var to = date.ToDateTime(window.End < clinic.ClosingTime ? window.End : clinic.ClosingTime);

            var t = RoundUp(from, intervalMinutes);
            while (t + duration <= to)
            {
                var end = t + duration;
                if (t > now && !booked.Any(b => Overlaps(t, end, b.Start, b.End)))
                    starts.Add(t);
                t = t.AddMinutes(intervalMinutes);
            }
        }

        return starts.Select(s => new SlotDto(s, s + duration)).ToList();
    }
}
