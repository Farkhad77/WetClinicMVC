using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Models;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

/// <summary>
/// Vaccination records are medical records: only admins and veterinarians use this controller,
/// and the service additionally checks that the veterinarian has an appointment with the pet.
/// </summary>
[Authorize(Roles = Roles.Staff)]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinations;
    private readonly IPetService _pets;

    public VaccinationsController(IVaccinationService vaccinations, IPetService pets)
    {
        _vaccinations = vaccinations;
        _pets = pets;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var user = User.ToCurrentUser();
        var pet = await _pets.GetAsync(petId, user);
        if (!pet.Succeeded || !await _vaccinations.CanManageAsync(petId, user))
            return NotFound();

        return View("Form", new VaccinationFormViewModel
        {
            PetId = petId,
            PetName = pet.Value!.Name,
            DateAdministered = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _vaccinations.AddAsync(model.PetId, User.ToCurrentUser(), ToRequest(model));
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View("Form", model);
        }

        TempData["Success"] = "The vaccination was recorded.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vaccinations.GetRecordAsync(id, User.ToCurrentUser());
        if (!result.Succeeded)
            return NotFound();

        var r = result.Value!;
        return View("Form", new VaccinationFormViewModel
        {
            Id = r.Id,
            PetId = r.PetId,
            PetName = r.PetName,
            VaccineName = r.VaccineName,
            DateAdministered = r.DateAdministered,
            NextDoseDate = r.NextDoseDate
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _vaccinations.UpdateAsync(id, User.ToCurrentUser(), ToRequest(model));
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View("Form", model);
        }

        TempData["Success"] = "The vaccination was updated.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int petId)
    {
        var result = await _vaccinations.DeleteAsync(id, User.ToCurrentUser());
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "The vaccination record was deleted.";
        else
            TempData["Error"] = string.Join(" ", result.Errors);

        return RedirectToAction("Details", "Pets", new { id = petId });
    }

    private void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }

    private static SaveVaccinationRequest ToRequest(VaccinationFormViewModel m)
        => new(m.VaccineName, m.DateAdministered!.Value, m.NextDoseDate);
}
