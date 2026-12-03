namespace WetClinicMVC.Services;

/// <summary>Bound from the "AppointmentLimits" section of appsettings.json. Missing keys use these defaults.</summary>
public class AppointmentLimitsOptions
{
    /// <summary>Spam protection: max appointments a member can have waiting for approval at once.</summary>
    public int MaxPendingPerUser { get; set; } = 3;

    /// <summary>Spam protection: max appointments a member can create per day (cancelled ones count too).</summary>
    public int MaxNewPerDayPerUser { get; set; } = 5;

    /// <summary>Appointments can only start on this grid (e.g. 09:00, 09:30, 10:00).</summary>
    public int SlotIntervalMinutes { get; set; } = 30;

    /// <summary>How far ahead an appointment can be booked.</summary>
    public int MaxDaysAhead { get; set; } = 60;
}
