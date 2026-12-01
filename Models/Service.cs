using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class Service
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "Duration must be between 5 and 480 minutes.")]
    [Display(Name = "Duration (minutes)")]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100000.")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
