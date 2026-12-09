using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.ViewModels;

/// <summary>Form model for adding AND editing a vaccination record.</summary>
public class VaccinationFormViewModel
{
    public static readonly string[] CommonVaccines =
        { "Rabies", "DHPP", "Bordetella", "Leptospirosis", "FVRCP", "FeLV (Feline leukemia)", "Parasite treatment" };

    public int Id { get; set; }
    public bool IsEdit => Id != 0;

    public int PetId { get; set; }
    public string? PetName { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Vaccine")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date given")]
    public DateOnly? DateAdministered { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Next dose (optional)")]
    public DateOnly? NextDoseDate { get; set; }
}
