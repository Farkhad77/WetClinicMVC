using WetClinicMVC.Models;

namespace WetClinicMVC.Services;

/// <summary>
/// Reusable "who may see/change this row" filters. Always filtering in the query (instead of loading the row
/// and checking afterwards) means a guessed ID simply returns "not found" - this is the IDOR protection.
/// </summary>
public static class QueryExtensions
{
    /// <summary>
    /// Admin: every pet. Others: pets they own, plus (for veterinarians) pets that have an appointment with them.
    /// </summary>
    public static IQueryable<Pet> VisibleTo(this IQueryable<Pet> pets, CurrentUser user)
    {
        if (user.IsAdmin)
            return pets;

        var userId = user.UserId;
        return pets.Where(p => p.OwnerId == userId || p.Appointments.Any(a => a.Veterinarian!.UserId == userId));
    }

    /// <summary>
    /// Pets whose medical records (vaccinations) the user may change:
    /// admin - all; veterinarian - only pets that have an appointment with them; owners - none.
    /// </summary>
    public static IQueryable<Pet> ManageableBy(this IQueryable<Pet> pets, CurrentUser user)
    {
        if (user.IsAdmin)
            return pets;

        var userId = user.UserId;
        return pets.Where(p => p.Appointments.Any(a => a.Veterinarian!.UserId == userId));
    }
}
