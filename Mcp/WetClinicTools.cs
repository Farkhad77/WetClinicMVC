using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using WetClinicMVC.Services;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Mcp;

/// <summary>
/// MCP tools. No business rules here: every tool calls the same services as the MVC pages and the REST API.
/// The caller is the owner of the access token, and the tools only ever work with that person's own data
/// (even if the token belongs to an admin).
/// </summary>
[McpServerToolType]
public class WetClinicTools
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IHttpContextAccessor _http;
    private readonly IAvailabilityService _availability;
    private readonly IVaccinationService _vaccinations;
    private readonly IAppointmentService _appointments;
    private readonly IPetService _pets;
    private readonly ICatalogService _catalog;

    public WetClinicTools(
        IHttpContextAccessor http,
        IAvailabilityService availability,
        IVaccinationService vaccinations,
        IAppointmentService appointments,
        IPetService pets,
        ICatalogService catalog)
    {
        _http = http;
        _availability = availability;
        _vaccinations = vaccinations;
        _appointments = appointments;
        _pets = pets;
        _catalog = catalog;
    }

    /// <summary>The token owner, always handled as a normal owner (never as admin) so only own data is reachable.</summary>
    private string UserId()
        => _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? throw new McpException("Not authenticated.");

    private CurrentUser Me() => new(UserId(), IsAdmin: false);

    private static string ToJson(object value) => JsonSerializer.Serialize(value, Json);

    private static McpException Fail(ServiceResult result)
        => new(string.Join(" ", result.Errors));

    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Lists the services the clinics offer (id, name, duration, price). Use the id as hizmetId in the other tools.")]
    public async Task<string> Hizmetler()
        => ToJson(await _catalog.GetActiveServicesAsync());

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Lists the caller's own pets (id, name, species). Use the id as hayvanId when booking.")]
    public async Task<string> Hayvanlarim()
    {
        var me = Me();
        var pets = (await _pets.ListAsync(me)).Where(p => p.OwnerId == me.UserId).ToList();
        return ToJson(pets);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Returns the veterinarians who are free on a date for a service, with their free start times. " +
                 "Takes the service length, working hours and existing appointments into account.")]
    public async Task<string> UygunSaatler(
        [Description("Service id (see the 'hizmetler' tool).")] int hizmetId,
        [Description("Date in yyyy-MM-dd format, e.g. 2026-12-14.")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new McpException("The date must be in yyyy-MM-dd format, e.g. 2026-12-14.");

        var result = await _availability.GetAvailableSlotsAsync(hizmetId, date);
        if (!result.Succeeded)
            throw Fail(result);

        return ToJson(result.Value!);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Vaccination history and upcoming or overdue vaccines of one of the caller's own pets, found by its name.")]
    public async Task<string> AsiTakvimi(
        [Description("The pet's name, e.g. Pamuk.")] string hayvanAdi)
    {
        var result = await _vaccinations.GetScheduleByPetNameAsync(hayvanAdi, UserId());
        if (!result.Succeeded)
            throw Fail(result);

        return ToJson(result.Value!);
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Requests an appointment for one of the caller's own pets. It is created as Pending and must be approved " +
                 "by the clinic. If the time is not free, or a limit is reached, the reason is returned as an error.")]
    public async Task<string> RandevuOlustur(
        [Description("Pet id (see the 'hayvanlarim' tool).")] int hayvanId,
        [Description("Service id (see the 'hizmetler' tool).")] int hizmetId,
        [Description("Veterinarian id (see the 'uygun_saatler' tool).")] int veterinerId,
        [Description("Start time in yyyy-MM-dd HH:mm format (clinic local time), e.g. 2026-12-14 10:30.")] string baslangic,
        [Description("Optional note for the clinic.")] string? notlar = null)
    {
        if (!DateTime.TryParse(baslangic?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            throw new McpException("The start time must be in yyyy-MM-dd HH:mm format, e.g. 2026-12-14 10:30.");

        var request = new CreateAppointmentRequest(hayvanId, hizmetId, veterinerId, start, notlar);
        var result = await _appointments.CreateAsync(Me(), request);
        if (!result.Succeeded)
            throw Fail(result);

        return ToJson(result.Value!);
    }
}
