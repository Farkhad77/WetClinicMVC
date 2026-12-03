using Microsoft.AspNetCore.Mvc;

namespace WetClinicMVC.Controllers
{
    using System.Diagnostics;
    using Microsoft.AspNetCore.Mvc;

    

    public class HomeController : Controller
    {
        public IActionResult Index() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View();
        }
    }
}
