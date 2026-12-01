using Microsoft.AspNetCore.Mvc;

namespace WetClinicMVC.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}
