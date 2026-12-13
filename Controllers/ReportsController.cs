using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WetClinicMVC.Services;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

/// <summary>Admin report page: appointments and revenue per service type (same service as the REST API).</summary>
public class ReportsController : AdminControllerBase
{
    private readonly IReportService _reports;
    private readonly IClinicService _clinics;

    public ReportsController(IReportService reports, IClinicService clinics)
    {
        _reports = reports;
        _clinics = clinics;
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int? clinicId)
    {
        var model = new ReportViewModel
        {
            From = from,
            To = to,
            ClinicId = clinicId,
            Clinics = (await _clinics.ListAsync())
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(), clinicId == c.Id))
                .ToList()
        };

        var result = await _reports.GetServiceReportAsync(from, to, clinicId);
        if (result.Succeeded)
            model.Report = result.Value;
        else
            AddErrors(result);

        return View(model);
    }
}
