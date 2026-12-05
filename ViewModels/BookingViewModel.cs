using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.ViewModels;

public class BookingViewModel
{
    public int? PetId { get; set; }
    public int? ServiceId { get; set; }
    public DateOnly? Date { get; set; }
    public string? Notes { get; set; }

    public IReadOnlyList<PetDto> Pets { get; set; } = new List<PetDto>();
    public IReadOnlyList<ServiceOptionDto> Services { get; set; } = new List<ServiceOptionDto>();

    /// <summary>Null until the user has chosen a service and a date.</summary>
    public IReadOnlyList<VeterinarianSlotsDto>? Slots { get; set; }

    public ServiceOptionDto? SelectedService => Services.FirstOrDefault(s => s.Id == ServiceId);
}
