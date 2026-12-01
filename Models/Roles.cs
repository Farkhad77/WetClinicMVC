namespace WetClinicMVC.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Veterinarian = "Veterinarian";
    public const string Member = "Member";

    public static readonly string[] All = { Admin, Veterinarian, Member };
}
