using System.ComponentModel.DataAnnotations;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.Validation;

namespace WetClinicMVC.ViewModels;

/// <summary>Form model for adding AND editing a pet.</summary>
public class PetCreateViewModel
{
    public static readonly string[] SpeciesOptions =
        { "Dog", "Cat", "Rabbit", "Bird", "Hamster", "Guinea pig", "Reptile", "Other" };

    public int Id { get; set; }
    public bool IsEdit => Id != 0;

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Species { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Birth date is required.")]
    [PastDate(MaxYearsAgo = 60, ErrorMessage = "Birth date cannot be in the future or more than 60 years ago.")]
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

    /// <summary>The owner or an admin can edit/delete the pet.</summary>
    public bool CanEdit { get; set; }

    /// <summary>Admin or the pet's veterinarian can add/edit/delete vaccination records.</summary>
    public bool CanManageVaccinations { get; set; }
}
