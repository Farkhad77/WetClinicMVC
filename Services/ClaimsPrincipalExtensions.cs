using System.Security.Claims;
using WetClinicMVC.Models;

namespace WetClinicMVC.Services;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Builds the <see cref="CurrentUser"/> for the logged-in user. Throws if nobody is logged in.</summary>
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("No authenticated user.");
        return new CurrentUser(userId, principal.IsInRole(Roles.Admin));
    }
}
