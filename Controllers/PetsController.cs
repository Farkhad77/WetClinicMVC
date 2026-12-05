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

        return View(new PetDetailsViewModel { Pet = pet.Value!, Schedule = schedule.Value! });
    }

    [HttpGet, Authorize(Roles = Roles.MemberOrAdmin)]
    public IActionResult Create() => View(new PetCreateViewModel());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Create(PetCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var request = new CreatePetRequest(
            model.Name, model.Species, model.Breed, model.BirthDate!.Value, model.WeightKg!.Value);

        var result = await _pets.CreateAsync(User.ToCurrentUser(), request);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = $"{result.Value!.Name} was added.";
        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }
}
