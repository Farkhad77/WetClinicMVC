namespace WetClinicMVC.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Veterinarian = "Veterinarian";
    public const string Member = "Member";

    /// <summary>For [Authorize(Roles = ...)]: people who can book appointments and own pets.</summary>
    public const string MemberOrAdmin = Member + "," + Admin;

    /// <summary>For [Authorize(Roles = ...)]: people who handle appointments (approve, reject, complete).</summary>
    public const string Staff = Admin + "," + Veterinarian;

    public static readonly string[] All = { Admin, Veterinarian, Member };
}
