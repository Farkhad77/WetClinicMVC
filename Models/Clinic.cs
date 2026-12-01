using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [Display(Name = "Opening time")]
    [DataType(DataType.Time)]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Display(Name = "Closing time")]
    [DataType(DataType.Time)]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
