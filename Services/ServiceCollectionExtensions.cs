namespace WetClinicMVC.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Single place where all application services are registered.
    /// Each new service gets one line here, so Program.cs does not change again.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AppointmentLimitsOptions>(configuration.GetSection("AppointmentLimits"));
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IPetService, PetService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IVaccinationService, VaccinationService>();

        // Admin panel
        services.AddScoped<IClinicService, ClinicService>();
        services.AddScoped<IServiceManagementService, ServiceManagementService>();
        services.AddScoped<IVeterinarianService, VeterinarianService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();

        // MCP access tokens
        services.AddScoped<IMcpTokenService, McpTokenService>();
        return services;
    }
}
