using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace WetClinicMVC.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}
