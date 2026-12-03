using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WetClinicMVC.Models;
using WetClinicMVC.Services;

namespace WetClinicMVC.Controllers;

/// <summary>
/// TEMPORARY test helper (Development environment only) so the services can be tried in the browser
/// before the real pages exist. Contains no logic - it only calls the services.
/// It uses GET for actions on purpose (easy to type in the address bar); DELETE THIS FILE once the
/// real MVC pages and the REST API are finished.
/// </summary>
[Authorize]
[Route("dev")]
public class DevController : Controller
{
    private readonly IWebHostEnvironment _env;
    private readonly IAvailabilityService _availability;
    private readonly IAppointmentService _appointments;
    private readonly IVaccinationService _vaccinations;

    public DevController(
        IWebHostEnvironment env,
        IAvailabilityService availability,
        IAppointmentService appointments,
        IVaccinationService vaccinations)
    {
        _env = env;
        _availability = availability;
        _appointments = appointments;
        _vaccinations = vaccinations;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!_env.IsDevelopment())
            context.Result = NotFound();
        base.OnActionExecuting(context);
    }

    // /dev/slots?serviceId=1&date=2026-12-07
    [HttpGet("slots")]
    public async Task<IActionResult> Slots(int serviceId, DateOnly date, int? veterinarianId)
    {
        var result = await _availability.GetAvailableSlotsAsync(serviceId, date, veterinarianId);
        return result.Succeeded ? Json(result.Value) : Failed(result);
    }

    // /dev/vaccines?petName=Pamuk
    [HttpGet("vaccines")]
    public async Task<IActionResult> Vaccines(string petName)
    {
        var result = await _vaccinations.GetScheduleByPetNameAsync(petName, User.ToCurrentUser().UserId);
        return result.Succeeded ? Json(result.Value) : Failed(result);
    }

    // /dev/appointments  or  /dev/appointments?status=Pending
    [HttpGet("appointments")]
    public async Task<IActionResult> Appointments(AppointmentStatus? status)
        => Json(await _appointments.ListAsync(User.ToCurrentUser(), status));

    // /dev/appointments/5
    [HttpGet("appointments/{id:int}")]
    public async Task<IActionResult> Appointment(int id)
    {
        var result = await _appointments.GetAsync(id, User.ToCurrentUser());
        return result.Succeeded ? Json(result.Value) : Failed(result);
    }

    // /dev/book?petId=1&serviceId=1&veterinarianId=1&start=2026-12-07T10:00
    [HttpGet("book")]
    public async Task<IActionResult> Book(int petId, int serviceId, int veterinarianId, DateTime start)
    {
        var request = new Services.Dtos.CreateAppointmentRequest(petId, serviceId, veterinarianId, start);
        var result = await _appointments.CreateAsync(User.ToCurrentUser(), request);
        return result.Succeeded ? Json(result.Value) : Failed(result);
    }

    [HttpGet("cancel/{id:int}")]
    public async Task<IActionResult> Cancel(int id)
        => Outcome(await _appointments.CancelAsync(id, User.ToCurrentUser()));

    [HttpGet("approve/{id:int}")]
    public async Task<IActionResult> Approve(int id)
        => Outcome(await _appointments.ApproveAsync(id, User.ToCurrentUser()));

    // /dev/reject/5?reason=Doctor is on leave
    [HttpGet("reject/{id:int}")]
    public async Task<IActionResult> Reject(int id, string reason)
        => Outcome(await _appointments.RejectAsync(id, User.ToCurrentUser(), reason));

    // /dev/complete/5?note=Healthy, no issues
    [HttpGet("complete/{id:int}")]
    public async Task<IActionResult> Complete(int id, string note)
        => Outcome(await _appointments.CompleteAsync(id, User.ToCurrentUser(), note));

    private IActionResult Outcome(ServiceResult result)
        => result.Succeeded ? Json(new { ok = true }) : Failed(result);

    private IActionResult Failed(ServiceResult result)
    {
        var body = new { errors = result.Errors };
        return result.Kind switch
        {
            ServiceErrorKind.NotFound => NotFound(body),
            ServiceErrorKind.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
            ServiceErrorKind.Conflict => Conflict(body),
            _ => BadRequest(body)
        };
    }
}
