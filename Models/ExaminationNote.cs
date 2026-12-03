using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    [Required, StringLength(2000)]
    public string Note { get; set; } = string.Empty;

    /// <summary>Clinic local time. Always set by the service (Npgsql refuses UTC values for "timestamp without time zone").</summary>
    public DateTime CreatedAt { get; set; }
}
