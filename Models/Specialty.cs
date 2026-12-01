using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

public class Specialty
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
