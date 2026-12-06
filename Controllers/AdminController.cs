using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;

namespace WetClinicMVC.Controllers;

public class AdminController : AdminControllerBase
{
    private readonly IDashboardService _dashboard;

    public AdminController(IDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _dashboard.GetAdminSummaryAsync());
}
