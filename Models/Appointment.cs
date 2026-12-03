using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    /// <summary>Clinic local time (stored as "timestamp without time zone").</summary>
    [Display(Name = "Start")]
    public DateTime StartTime { get; set; }

    [Display(Name = "End")]
    public DateTime EndTime { get; set; }

    // Snapshots: later edits to the service must not change past appointments.
    [Display(Name = "Duration (minutes)")]
    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(300)]
    [Display(Name = "Rejection reason")]
    public string? RejectionReason { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>Clinic local time. Always set by the service (Npgsql refuses UTC values for "timestamp without time zone").</summary>
    public DateTime CreatedAt { get; set; }

    public ExaminationNote? ExaminationNote { get; set; }
}
