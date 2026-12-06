using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

public class ServicesController : AdminControllerBase
{
    private readonly IServiceManagementService _services;
    private readonly IClinicService _clinics;

    public ServicesController(IServiceManagementService services, IClinicService clinics)
    {
        _services = services;
        _clinics = clinics;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId)
        => View(new ServiceListViewModel
        {
            Items = await _services.ListAsync(clinicId),
            Clinics = await _clinics.ListAsync(),
            ClinicId = clinicId
        });

    [HttpGet]
    public async Task<IActionResult> Create(int? clinicId)
    {
        var model = new ServiceFormViewModel { ClinicId = clinicId };
        await FillListsAsync(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillListsAsync(model);
            return View("Form", model);
        }

        var result = await _services.CreateAsync(ToRequest(model));
        if (!result.Succeeded)
        {
            AddErrors(result);
            await FillListsAsync(model);
            return View("Form", model);
        }

        TempData["Success"] = $"{result.Value!.Name} was added to {result.Value.ClinicName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _services.GetAsync(id);
        if (!result.Succeeded)
            return NotFound();

        var s = result.Value!;
        return View("Form", new ServiceFormViewModel
        {
            Id = s.Id,
            ClinicId = s.ClinicId,
            ClinicName = s.ClinicName,
            Name = s.Name,
            Description = s.Description,
            DurationMinutes = s.DurationMinutes,
            Price = s.Price,
            IsActive = s.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            await FillListsAsync(model);
            return View("Form", model);
        }

        var result = await _services.UpdateAsync(id, ToRequest(model));
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            AddErrors(result);
            await FillListsAsync(model);
            return View("Form", model);
        }

        TempData["Success"] = "The service was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
        => AfterDelete(await _services.DeleteAsync(id), "The service was deleted.");

    private async Task FillListsAsync(ServiceFormViewModel model)
    {
        model.Clinics = await _clinics.ListAsync();
        if (model.IsEdit && model.ClinicName is null)
            model.ClinicName = model.Clinics.FirstOrDefault(c => c.Id == model.ClinicId)?.Name;
    }

    private static SaveServiceRequest ToRequest(ServiceFormViewModel m)
        => new(m.ClinicId!.Value, m.Name, m.Description, m.DurationMinutes!.Value, m.Price!.Value, m.IsActive);
}
