using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db) => _db = db;

    public async Task<ServiceResult<ServiceReportDto>> GetServiceReportAsync(DateOnly? from, DateOnly? to, int? clinicId)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return ServiceResult<ServiceReportDto>.Failure("'from' must not be later than 'to'.");

        var query = _db.Appointments.AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled);

        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }

        if (to.HasValue)
        {
            var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < endExclusive);
        }

        if (clinicId.HasValue)
        {
            var id = clinicId.Value;
            query = query.Where(a => a.Veterinarian!.ClinicId == id);
        }

        // Group by service type (name), e.g. all "Examination" appointments of every clinic together.
        var groups = await query
            .GroupBy(a => a.Service!.Name)
            .Select(g => new
            {
                Name = g.Key,
                Count = g.Count(),
                Completed = g.Count(a => a.Status == AppointmentStatus.Completed),
                Revenue = g.Sum(a => a.Status == AppointmentStatus.Completed ? a.Price : 0m)
            })
            .OrderByDescending(r => r.Revenue)
            .ThenBy(r => r.Name)
            .ToListAsync();

        var rows = groups
            .Select(r => new ServiceReportRowDto(r.Name, r.Count, r.Completed, r.Revenue))
            .ToList();

        var report = new ServiceReportDto(
            from, to, clinicId,
            rows.Sum(r => r.AppointmentCount),
            rows.Sum(r => r.CompletedCount),
            rows.Sum(r => r.Revenue),
            rows);

        return ServiceResult<ServiceReportDto>.Success(report);
    }
}
