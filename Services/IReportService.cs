using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IReportService
{
    /// <summary>
    /// Appointments and revenue per service type.
    /// "AppointmentCount" counts every appointment that is not rejected or cancelled;
    /// "Revenue" is the price of completed appointments only. The date range filters by appointment start date.
    /// </summary>
    Task<ServiceResult<ServiceReportDto>> GetServiceReportAsync(DateOnly? from, DateOnly? to, int? clinicId);
}
