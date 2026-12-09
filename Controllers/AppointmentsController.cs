using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Models;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

/// <summary>Thin controller: reads the request, calls the services, picks the view or redirect.</summary>
[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointments;
    private readonly IAvailabilityService _availability;
    private readonly IPetService _pets;
    private readonly ICatalogService _catalog;

    public AppointmentsController(
        IAppointmentService appointments,
        IAvailabilityService availability,
        IPetService pets,
        ICatalogService catalog)
    {
        _appointments = appointments;
        _availability = availability;
        _pets = pets;
        _catalog = catalog;
    }

    [HttpGet]
    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        var items = await _appointments.ListAsync(User.ToCurrentUser(), status);
        return View(new AppointmentListViewModel { Items = items, Status = status });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointments.GetAsync(id, User.ToCurrentUser());
        if (!result.Succeeded)
            return NotFound();

        return View(result.Value);
    }

    // ---------------------------------------------------------------- booking

    [HttpGet, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Create(int? petId, int? serviceId, DateOnly? date, string? notes)
    {
        var user = User.ToCurrentUser();
        var pets = await _pets.ListAsync(user);

        var model = new BookingViewModel
        {
            PetId = petId ?? (pets.Count == 1 ? pets[0].Id : null),
            ServiceId = serviceId,
            Date = date,
            Notes = notes,
            Pets = pets,
            Services = await _catalog.GetActiveServicesAsync()
        };

        if (serviceId.HasValue && date.HasValue)
        {
            var slots = await _availability.GetAvailableSlotsAsync(serviceId.Value, date.Value);
            if (slots.Succeeded)
            {
                model.Slots = slots.Value;
            }
            else
            {
                foreach (var error in slots.Errors)
                    ModelState.AddModelError(string.Empty, error);
            }
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.MemberOrAdmin)]
    public async Task<IActionResult> Book(int petId, int serviceId, int veterinarianId, DateTime start, string? notes)
    {
        var request = new CreateAppointmentRequest(petId, serviceId, veterinarianId, start, notes);
        var result = await _appointments.CreateAsync(User.ToCurrentUser(), request);

        if (result.Succeeded)
        {
            TempData["Success"] = "Your appointment request was sent. It is waiting for approval.";
            return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
        }

        // Show the reason (taken slot, limit reached, ...) and bring the user back to the same search.
        TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Create), new
        {
            petId,
            serviceId,
            date = start.ToString("yyyy-MM-dd"),
            notes
        });
    }

    // ---------------------------------------------------------------- changes

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
        => BackToDetails(id, await _appointments.CancelAsync(id, User.ToCurrentUser()), "The appointment was cancelled.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Approve(int id)
        => BackToDetails(id, await _appointments.ApproveAsync(id, User.ToCurrentUser()), "The appointment was approved.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Reject(int id, string reason)
        => BackToDetails(id, await _appointments.RejectAsync(id, User.ToCurrentUser(), reason), "The appointment was rejected.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Complete(int id, string note)
        => BackToDetails(id, await _appointments.CompleteAsync(id, User.ToCurrentUser(), note), "The appointment was completed and the note saved.");

    // ------------------------------------------------------ admin: reschedule / delete

    [HttpGet, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Reschedule(int id, DateOnly? date)
    {
        var appointment = await _appointments.GetAsync(id, User.ToCurrentUser());
        if (!appointment.Succeeded)
            return NotFound();

        var model = new RescheduleViewModel { Appointment = appointment.Value!, Date = date };

        if (date.HasValue)
        {
            var slots = await _availability.GetAvailableSlotsAsync(appointment.Value!.ServiceId, date.Value);
            if (slots.Succeeded)
            {
                model.Slots = slots.Value;
            }
            else
            {
                foreach (var error in slots.Errors)
                    ModelState.AddModelError(string.Empty, error);
            }
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Reschedule(int id, int veterinarianId, DateTime start)
    {
        var result = await _appointments.RescheduleAsync(id, User.ToCurrentUser(), veterinarianId, start);
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();

        if (result.Succeeded)
        {
            TempData["Success"] = "The appointment was rescheduled.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Reschedule), new { id, date = start.ToString("yyyy-MM-dd") });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointments.DeleteAsync(id, User.ToCurrentUser());
        if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();

        if (result.Succeeded)
        {
            TempData["Success"] = "The appointment was deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    private IActionResult BackToDetails(int id, ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else if (result.Kind == ServiceErrorKind.NotFound)
            return NotFound();
        else
            TempData["Error"] = string.Join(" ", result.Errors);

        return RedirectToAction(nameof(Details), new { id });
    }
}
