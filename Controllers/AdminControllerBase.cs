using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Models;
using WetClinicMVC.Services;

namespace WetClinicMVC.Controllers;

/// <summary>Base for the admin panel controllers: only the Admin role may use them.</summary>
[Authorize(Roles = Roles.Admin)]
public abstract class AdminControllerBase : Controller
{
    protected void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }

    /// <summary>Flash message + back to the list after a delete.</summary>
    protected IActionResult AfterDelete(ServiceResult result, string successMessage)
    {
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = string.Join(" ", result.Errors);

        return RedirectToAction("Index");
    }
}
