using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Models;

namespace WetClinicMVC.Data;

public static class DbSeeder
{
    public const string AdminEmail = "b231210568@sakarya.edu.tr";
    public const string AdminPassword = "sau";

    // Demo accounts (password "sau" for all, for easy testing).
    private const string DemoPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await EnsureUserAsync(userManager, AdminEmail, "System Admin", AdminPassword, Roles.Admin);

        if (await db.Clinics.AnyAsync())
            return; // demo data already seeded

        // ---- Specialties ----
        var small = new Specialty { Name = "Small Animal" };
        var exotic = new Specialty { Name = "Exotic Animal" };
        var surgery = new Specialty { Name = "Surgery" };
        var derm = new Specialty { Name = "Dermatology" };
        db.Specialties.AddRange(small, exotic, surgery, derm);

        // ---- Clinics ----
        var clinic1 = new Clinic
        {
            Name = "Sakarya Pet Clinic",
            Address = "Serdivan, Sakarya",
            Phone = "+90 264 000 00 01",
            OpeningTime = new TimeOnly(8, 0),
            ClosingTime = new TimeOnly(19, 0)
        };
        var clinic2 = new Clinic
        {
            Name = "Adapazari Vet Center",
            Address = "Adapazari, Sakarya",
            Phone = "+90 264 000 00 02",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0)
        };
        db.Clinics.AddRange(clinic1, clinic2);

        // ---- Services ----
        Service S(Clinic c, string name, int minutes, decimal price, string desc) =>
            new() { Clinic = c, Name = name, DurationMinutes = minutes, Price = price, Description = desc };

        var c1Exam = S(clinic1, "Examination", 30, 500m, "General health check");
        var c1Vacc = S(clinic1, "Vaccination", 20, 300m, "Routine vaccination");
        var c1Neut = S(clinic1, "Neutering", 90, 3500m, "Spay / neuter surgery");
        var c1Dent = S(clinic1, "Dental Cleaning", 60, 1800m, "Scaling and polishing");
        var c1Groom = S(clinic1, "Grooming", 45, 700m, "Bath, shave and care");

        var c2Exam = S(clinic2, "Examination", 30, 450m, "General health check");
        var c2Vacc = S(clinic2, "Vaccination", 20, 280m, "Routine vaccination");
        var c2Dent = S(clinic2, "Dental Cleaning", 60, 1700m, "Scaling and polishing");

        db.Services.AddRange(c1Exam, c1Vacc, c1Neut, c1Dent, c1Groom, c2Exam, c2Vacc, c2Dent);

        // ---- Veterinarians (+ login accounts) ----
        var u1 = await EnsureUserAsync(userManager, "ayse.yilmaz@wetclinic.local", "Dr. Ayse Yilmaz", DemoPassword, Roles.Veterinarian);
        var u2 = await EnsureUserAsync(userManager, "mehmet.kaya@wetclinic.local", "Dr. Mehmet Kaya", DemoPassword, Roles.Veterinarian);
        var u3 = await EnsureUserAsync(userManager, "elif.demir@wetclinic.local", "Dr. Elif Demir", DemoPassword, Roles.Veterinarian);

        var vet1 = new Veterinarian
        {
            Clinic = clinic1, User = u1, FullName = u1.FullName,
            Specialties = { small, derm },
            Services = { c1Exam, c1Vacc, c1Groom }
        };
        var vet2 = new Veterinarian
        {
            Clinic = clinic1, User = u2, FullName = u2.FullName,
            Specialties = { small, surgery },
            Services = { c1Exam, c1Neut, c1Dent }
        };
        var vet3 = new Veterinarian
        {
            Clinic = clinic2, User = u3, FullName = u3.FullName,
            Specialties = { exotic, small },
            Services = { c2Exam, c2Vacc, c2Dent }
        };

        foreach (var vet in new[] { vet1, vet2, vet3 })
        {
            // Monday-Friday, 09:00-17:00 (editable later from the clinic panel).
            for (var day = DayOfWeek.Monday; day <= DayOfWeek.Friday; day++)
            {
                vet.Availabilities.Add(new VeterinarianAvailability
                {
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0)
                });
            }
        }
        db.Veterinarians.AddRange(vet1, vet2, vet3);

        // ---- Demo member with a pet (handy for testing the MCP tools later) ----
        var member = await EnsureUserAsync(userManager, "owner@wetclinic.local", "Demo Owner", DemoPassword, Roles.Member);
        var pamuk = new Pet
        {
            Owner = member,
            Name = "Pamuk",
            Species = "Cat",
            Breed = "British Shorthair",
            BirthDate = new DateOnly(2022, 3, 15),
            WeightKg = 4.2m,
            Vaccinations =
            {
                new VaccinationRecord { VaccineName = "Rabies", DateAdministered = new DateOnly(2025, 6, 10), NextDoseDate = new DateOnly(2026, 6, 10) },
                new VaccinationRecord { VaccineName = "FVRCP", DateAdministered = new DateOnly(2026, 3, 1), NextDoseDate = new DateOnly(2027, 3, 1) }
            }
        };
        db.Pets.Add(pamuk);

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, string email, string fullName, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create user {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
