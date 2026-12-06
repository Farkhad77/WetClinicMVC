using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

public class VeterinariansController : AdminControllerBase
{
    private readonly IVeterinarianService _vets;
    private readonly IClinicService _clinics;
    private readonly IServiceManagementService _services;

    public VeterinariansController(
        IVeterinarianService vets,
        IClinicService clinics,
        IServiceManagementService services)
    {
        _vets = vets;
        _clinics = clinics;
        _services = services;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId)
        => View(new VeterinarianListViewModel
        {
            Items = await _vets.ListAsync(clinicId),
            Clinics = await _clinics.ListAsync(),
            ClinicId = clinicId
        });

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel();
        await FillListsAsync(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillListsAsync(model);
            return View("Form", model);
        }

        var result = await _vets.CreateAsync(ToRequest(model));
        if (!result.Succeeded)
        {
            AddErrors(result);
            await FillListsAsync(model);
            return View("Form", model);
        }

        TempData["Success"] = $"{result.Value!.FullName} was added. Next, set their weekly working hours.";
        return RedirectToAction(nameof(Availability), new { id = result.Value.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vets.GetAsync(id);
        if (!result.Succeeded)
            return NotFound();

        var v = result.Value!;
        var model = new VeterinarianFormViewModel
        {
            Id = v.Id,
            ClinicId = v.ClinicId,
            ClinicName = v.ClinicName,
            FullName = v.FullName,
            Bio = v.Bio,
            IsActive = v.IsActive,
            ExistingAccountEmail = v.AccountEmail,
            SpecialtyIds = v.Specialties.Select(s => s.Id).ToList(),
            ServiceIds = v.Services.Select(s => s.Id).ToList()
        };
        await FillListsAsync(model);
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            await FillListsAsync(model);
            return View("Form", model);
        }

        var result = await _vets.UpdateAsync(id, ToRequest(model));
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            AddErrors(result);
            await FillListsAsync(model);
            return View("Form", model);
        }

        TempData["Success"] = "The veterinarian was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
        => AfterDelete(await _vets.DeleteAsync(id), "The veterinarian was deleted.");

    // ----------------------------------------------------- weekly working hours

    [HttpGet]
    public async Task<IActionResult> Availability(int id)
    {
        var result = await _vets.GetAsync(id);
        if (!result.Succeeded)
            return NotFound();

        return View(result.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int id, DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
    {
        var result = await _vets.AddAvailabilityAsync(id, new AddAvailabilityRequest(day, startTime, endTime));
        return BackToAvailability(id, result, "The working hours were added.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAvailability(int id, int availabilityId)
    {
        var result = await _vets.RemoveAvailabilityAsync(id, availabilityId);
        return BackToAvailability(id, result, "The working hours were removed.");
    }

    private IActionResult BackToAvailability(int id, ServiceResult result, string successMessage)
    {
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = string.Join(" ", result.Errors);

        return RedirectToAction(nameof(Availability), new { id });
    }

    // ---------------------------------------------------------------- helpers

    private async Task FillListsAsync(VeterinarianFormViewModel model)
    {
        model.Clinics = await _clinics.ListAsync();
        model.Specialties = await _vets.ListSpecialtiesAsync();
        model.Services = await _services.ListAsync();
        if (model.IsEdit && model.ClinicName is null)
            model.ClinicName = model.Clinics.FirstOrDefault(c => c.Id == model.ClinicId)?.Name;
    }

    private static SaveVeterinarianRequest ToRequest(VeterinarianFormViewModel m)
        => new(m.ClinicId!.Value, m.FullName, m.Bio, m.IsActive, m.SpecialtyIds, m.ServiceIds,
               m.AccountEmail, m.AccountPassword);
}
