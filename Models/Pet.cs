using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class Pet
{
    public int Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Species { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Breed { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateOnly BirthDate { get; set; }

    [Range(0.01, 500, ErrorMessage = "Weight must be between 0.01 and 500 kg.")]
    [Display(Name = "Weight (kg)")]
    public decimal WeightKg { get; set; }

    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
