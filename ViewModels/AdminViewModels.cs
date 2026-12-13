using System.ComponentModel.DataAnnotations;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.Validation;

namespace WetClinicMVC.ViewModels;

public class ClinicFormViewModel
{
    public int Id { get; set; }
    public bool IsEdit => Id != 0;

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Opening time")]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Required]
    [IsAfter(nameof(OpeningTime), "Closing time must be after opening time.")]
    [DataType(DataType.Time)]
    [Display(Name = "Closing time")]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class ServiceFormViewModel
{
    public int Id { get; set; }
    public bool IsEdit => Id != 0;

    [Required(ErrorMessage = "Please select a clinic.")]
    [Display(Name = "Clinic")]
    public int? ClinicId { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(5, 480, ErrorMessage = "Duration must be between 5 and 480 minutes.")]
    [Display(Name = "Duration (minutes)")]
    public int? DurationMinutes { get; set; } = 30;

    [Required]
    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100000.")]
    public decimal? Price { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    // Display only (not posted back):
    public IReadOnlyList<ClinicDto> Clinics { get; set; } = new List<ClinicDto>();
    public string? ClinicName { get; set; }
}

public class ServiceListViewModel
{
    public IReadOnlyList<ServiceDto> Items { get; set; } = new List<ServiceDto>();
    public IReadOnlyList<ClinicDto> Clinics { get; set; } = new List<ClinicDto>();
    public int? ClinicId { get; set; }
}

public class VeterinarianFormViewModel
{
    public int Id { get; set; }
    public bool IsEdit => Id != 0;

    [Required(ErrorMessage = "Please select a clinic.")]
    [Display(Name = "Clinic")]
    public int? ClinicId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Bio { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public List<int> SpecialtyIds { get; set; } = new();
    public List<int> ServiceIds { get; set; } = new();

    // Login account (only when creating)
    [EmailAddress]
    [Display(Name = "Login email")]
    public string? AccountEmail { get; set; }

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Password must be at least 3 characters.")]
    [Display(Name = "Login password")]
    public string? AccountPassword { get; set; }

    // Display only (not posted back):
    public string? ClinicName { get; set; }
    public string? ExistingAccountEmail { get; set; }
    public IReadOnlyList<ClinicDto> Clinics { get; set; } = new List<ClinicDto>();
    public IReadOnlyList<LookupDto> Specialties { get; set; } = new List<LookupDto>();
    public IReadOnlyList<ServiceDto> Services { get; set; } = new List<ServiceDto>();
}

public class VeterinarianListViewModel
{
    public IReadOnlyList<VeterinarianDto> Items { get; set; } = new List<VeterinarianDto>();
    public IReadOnlyList<ClinicDto> Clinics { get; set; } = new List<ClinicDto>();
    public int? ClinicId { get; set; }
}
