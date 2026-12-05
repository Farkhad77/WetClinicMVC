using System.ComponentModel.DataAnnotations;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.ViewModels;

public class PetCreateViewModel
{
    public static readonly string[] SpeciesOptions =
        { "Dog", "Cat", "Rabbit", "Bird", "Hamster", "Guinea pig", "Reptile", "Other" };

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Species { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Birth date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Weight is required.")]
    [Range(0.01, 500, ErrorMessage = "Weight must be between 0.01 and 500 kg.")]
    [Display(Name = "Weight (kg)")]
    public decimal? WeightKg { get; set; }
}

public class PetDetailsViewModel
{
    public PetDto Pet { get; set; } = null!;
    public VaccinationScheduleDto Schedule { get; set; } = null!;
}
