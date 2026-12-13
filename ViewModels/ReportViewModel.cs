using Microsoft.AspNetCore.Mvc.Rendering;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.ViewModels;

public class ReportViewModel
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? ClinicId { get; set; }

    public IReadOnlyList<SelectListItem> Clinics { get; set; } = Array.Empty<SelectListItem>();

    /// <summary>Null when the filters are invalid (the error is shown on the page).</summary>
    public ServiceReportDto? Report { get; set; }
}
