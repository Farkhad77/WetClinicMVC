using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

public class ClinicsController : AdminControllerBase
{
    private readonly IClinicService _clinics;

    public ClinicsController(IClinicService clinics) => _clinics = clinics;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _clinics.ListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new ClinicFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _clinics.CreateAsync(ToRequest(model));
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View("Form", model);
        }

        TempData["Success"] = $"{result.Value!.Name} was created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _clinics.GetAsync(id);
        if (!result.Succeeded)
            return NotFound();

        var c = result.Value!;
        return View("Form", new ClinicFormViewModel
        {
            Id = c.Id,
            Name = c.Name,
            Address = c.Address,
            Phone = c.Phone,
            OpeningTime = c.OpeningTime,
            ClosingTime = c.ClosingTime,
            IsActive = c.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _clinics.UpdateAsync(id, ToRequest(model));
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View("Form", model);
        }

        TempData["Success"] = "The clinic was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
        => AfterDelete(await _clinics.DeleteAsync(id), "The clinic was deleted.");

    private static SaveClinicRequest ToRequest(ClinicFormViewModel m)
        => new(m.Name, m.Address, m.Phone, m.OpeningTime, m.ClosingTime, m.IsActive);
}
