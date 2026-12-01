using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

/// <summary>A weekly recurring working window, e.g. every Monday 09:00-17:00.</summary>
public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Day")]
    public DayOfWeek DayOfWeek { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Start")]
    public TimeOnly StartTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "End")]
    public TimeOnly EndTime { get; set; }
}
