using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.ViewModels;

public class RescheduleViewModel
{
    public AppointmentDto Appointment { get; set; } = null!;
    public DateOnly? Date { get; set; }

    /// <summary>Null until a day has been chosen.</summary>
    public IReadOnlyList<VeterinarianSlotsDto>? Slots { get; set; }
}
