using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Vaccine")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Date given")]
    public DateOnly DateAdministered { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Next dose")]
    public DateOnly? NextDoseDate { get; set; }
}
