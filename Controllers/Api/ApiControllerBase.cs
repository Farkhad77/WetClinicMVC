using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;

namespace WetClinicMVC.Controllers.Api;

/// <summary>
/// Base for the REST API controllers. They contain no business rules: they call the same services as the
/// MVC pages and translate a <see cref="ServiceResult"/> into the right HTTP status code.
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>The caller, built from the login cookie.</summary>
    protected CurrentUser Me() => User.ToCurrentUser();

    /// <summary>400 / 403 / 404 / 409 with a ProblemDetails body that carries the service's message.</summary>
    protected ActionResult Failure(ServiceResult result)
    {
        var (status, title) = result.Kind switch
        {
            ServiceErrorKind.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ServiceErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ServiceErrorKind.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status400BadRequest, "Bad request")
        };

        return Problem(title: title, detail: string.Join(" ", result.Errors), statusCode: status);
    }

    /// <summary>200 with the value, or the matching error.</summary>
    protected ActionResult<T> FromResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
            return Failure(result);

        return Ok(result.Value);
    }

    /// <summary>204 on success, or the matching error.</summary>
    protected ActionResult NoContentOrFailure(ServiceResult result)
    {
        if (!result.Succeeded)
            return Failure(result);

        return NoContent();
    }
}
