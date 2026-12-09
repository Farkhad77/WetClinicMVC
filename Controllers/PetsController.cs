using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Models;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

/// <summary>Thin controller: reads the request, calls the services, picks the view or redirect.</summary>
[Authorize]
public class PetsController : Controller
{
    private readonly IPetService _pets;
    private readonly IVaccinationService _vaccinations;

    public PetsController(IPetService pets, IVaccinationService vaccinations)
    {
        _pets = pets;
        _vaccinations = vaccinations;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
        => View(await _pets.ListAsync(User.ToCurrentUser()));

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var user = User.ToCurrentUser();

        var pet = await _pets.GetAsync(id, user);
        if (!pet.Succeeded)
            return NotFound();

        var schedule = await _vaccinations.GetScheduleAsync(id, user);
        if (!schedule.Succeeded)
            return NotFound();

        return View(new PetDetailsViewModel
        {
            Pet = pet.Value!,
            Schedule = schedule.Value!,
            CanEdit = user.IsAdmin || pet.Value!.OwnerId == user.UserId,
            CanManageVaccinations = await _vaccinations.CanManageAsync(id, user)
        });
    }

    // ---------------------------------------------------------------- create

    [HttpGet, Authorize(Roles = Roles.MemberOrAdmin)]
    public IActionResult Create() => View(new PetCreateViewModel());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Create(PetCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _pets.CreateAsync(User.ToCurrentUser(), ToRequest(model));
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        TempData["Success"] = $"{result.Value!.Name} was added.";
        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }

    // ------------------------------------------------------------ edit / delete

    [HttpGet, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Edit(int id)
    {
        var user = User.ToCurrentUser();
        var result = await _pets.GetAsync(id, user);

        // Visible is not the same as editable: only the owner (or an admin) may change a pet.
        if (!result.Succeeded || !(user.IsAdmin || result.Value!.OwnerId == user.UserId))
            return NotFound();

        var p = result.Value!;
        return View("Create", new PetCreateViewModel
        {
            Id = p.Id,
            Name = p.Name,
            Species = p.Species,
            Breed = p.Breed,
            BirthDate = p.BirthDate,
            WeightKg = p.WeightKg
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Edit(int id, PetCreateViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Create", model);

        var result = await _pets.UpdateAsync(id, User.ToCurrentUser(), ToRequest(model));
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View("Create", model);
        }

        TempData["Success"] = "The pet was updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _pets.DeleteAsync(id, User.ToCurrentUser());
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();

        if (result.Succeeded)
        {
            TempData["Success"] = "The pet was deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    private void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }

    private static CreatePetRequest ToRequest(PetCreateViewModel m)
        => new(m.Name, m.Species, m.Breed, m.BirthDate!.Value, m.WeightKg!.Value);
}
