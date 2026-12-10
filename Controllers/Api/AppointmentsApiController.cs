using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Models;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Controllers.Api;

public record RejectAppointmentRequest(string Reason);

public record CompleteAppointmentRequest(string Note);

/// <summary>Appointments. Every call is limited to what the caller may see or change.</summary>
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsApiController(IAppointmentService appointments) => _appointments = appointments;

    /// <summary>The caller's appointments (admin: all), newest first. Optional status filter.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> List([FromQuery] AppointmentStatus? status)
        => Ok(await _appointments.ListAsync(Me(), status));

    /// <summary>One appointment. 404 if it does not exist or is not the caller's.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDto>> Get(int id)
        => FromResult(await _appointments.GetAsync(id, Me()));

    /// <summary>
    /// Requests an appointment; it is created as Pending. Returns 409 with the reason if the time is taken
    /// or a limit is reached, 400 if the time is outside working hours, 404 for an unknown or foreign pet.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.MemberOrAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request)
    {
        var result = await _appointments.CreateAsync(Me(), request);
        if (!result.Succeeded)
            return Failure(result);

        return CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Cancels a pending or approved future appointment (owner or admin).</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.MemberOrAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Cancel(int id)
        => NoContentOrFailure(await _appointments.CancelAsync(id, Me()));

    /// <summary>Approves a pending appointment (admin or its veterinarian).</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Roles.Staff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Approve(int id)
        => NoContentOrFailure(await _appointments.ApproveAsync(id, Me()));

    /// <summary>Rejects a pending appointment; a reason is required.</summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Roles.Staff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Reject(int id, RejectAppointmentRequest request)
        => NoContentOrFailure(await _appointments.RejectAsync(id, Me(), request.Reason));

    /// <summary>Completes an approved appointment whose time has started and saves the examination note.</summary>
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = Roles.Staff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Complete(int id, CompleteAppointmentRequest request)
        => NoContentOrFailure(await _appointments.CompleteAsync(id, Me(), request.Note));
}
