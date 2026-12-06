using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IDashboardService
{
    Task<AdminSummaryDto> GetAdminSummaryAsync();
}
