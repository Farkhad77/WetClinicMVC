using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.ViewModels;

public class AppointmentListViewModel
{
    public IReadOnlyList<AppointmentDto> Items { get; set; } = new List<AppointmentDto>();
    public AppointmentStatus? Status { get; set; }
}
