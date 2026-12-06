using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _clock;

    public DashboardService(ApplicationDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<AdminSummaryDto> GetAdminSummaryAsync()
    {
        var todayStart = _clock.GetLocalNow().DateTime.Date;
        var todayEnd = todayStart.AddDays(1);

        // Sequential on purpose: one DbContext cannot run queries in parallel.
        var clinics = await _db.Clinics.CountAsync();
        var services = await _db.Services.CountAsync();
        var vets = await _db.Veterinarians.CountAsync();
        var pets = await _db.Pets.CountAsync();
        var pending = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);
        var today = await _db.Appointments.CountAsync(a =>
            a.StartTime >= todayStart && a.StartTime < todayEnd
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        return new AdminSummaryDto(clinics, services, vets, pets, pending, today);
    }
}
