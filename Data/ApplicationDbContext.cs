using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Models;

namespace WetClinicMVC.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();
    public DbSet<McpAccessToken> McpAccessTokens => Set<McpAccessToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Service>(e =>
        {
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.HasOne(x => x.Clinic).WithMany(c => c.Services)
                .HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Veterinarian>(e =>
        {
            e.HasOne(x => x.Clinic).WithMany(c => c.Veterinarians)
                .HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.User).WithMany()
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);

            // Many-to-many: a vet can perform many services, a service can be done by many vets.
            e.HasMany(x => x.Services).WithMany(s => s.Veterinarians);
            e.HasMany(x => x.Specialties).WithMany(s => s.Veterinarians);
        });

        builder.Entity<Specialty>().HasIndex(x => x.Name).IsUnique();

        builder.Entity<McpAccessToken>(e =>
        {
            e.HasOne(x => x.User).WithMany()
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TokenHash).IsUnique();

            // Clinic local time, same as appointments (Npgsql refuses non-UTC values for "timestamp with time zone").
            e.Property(x => x.CreatedAt).HasColumnType("timestamp without time zone");
            e.Property(x => x.ExpiresAt).HasColumnType("timestamp without time zone");
            e.Property(x => x.LastUsedAt).HasColumnType("timestamp without time zone");
            e.Property(x => x.RevokedAt).HasColumnType("timestamp without time zone");
        });

        builder.Entity<VeterinarianAvailability>(e =>
        {
            e.HasOne(x => x.Veterinarian).WithMany(v => v.Availabilities)
                .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.VeterinarianId, x.DayOfWeek });
        });

        builder.Entity<Pet>(e =>
        {
            e.Property(x => x.WeightKg).HasPrecision(6, 2);
            e.HasOne(x => x.Owner).WithMany(u => u.Pets)
                .HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.OwnerId);
        });

        builder.Entity<VaccinationRecord>(e =>
        {
            e.HasOne(x => x.Pet).WithMany(p => p.Vaccinations)
                .HasForeignKey(x => x.PetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Appointment>(e =>
        {
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.Property(x => x.StartTime).HasColumnType("timestamp without time zone");
            e.Property(x => x.EndTime).HasColumnType("timestamp without time zone");
            e.Property(x => x.CreatedAt).HasColumnType("timestamp without time zone");

            e.HasOne(x => x.Pet).WithMany(p => p.Appointments)
                .HasForeignKey(x => x.PetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Service).WithMany()
                .HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Veterinarian).WithMany(v => v.Appointments)
                .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Restrict);

            // Speeds up the overlap check for a vet's day.
            e.HasIndex(x => new { x.VeterinarianId, x.StartTime });
        });

        builder.Entity<ExaminationNote>(e =>
        {
            e.Property(x => x.CreatedAt).HasColumnType("timestamp without time zone");
            e.HasOne(x => x.Appointment).WithOne(a => a.ExaminationNote)
                .HasForeignKey<ExaminationNote>(x => x.AppointmentId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
