using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using WetClinicMVC.Auth;
using WetClinicMVC.Data;
using WetClinicMVC.Mcp;
using WetClinicMVC.Models;
using WetClinicMVC.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // The assignment requires the admin password "sau", so the default rules are relaxed.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // The REST API answers 401/403 instead of redirecting to the login page.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// All business services (AccountService, AppointmentService, ...) are registered in one place.
builder.Services.AddApplicationServices(builder.Configuration);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // "status": "Pending" instead of "status": 0 in the API responses.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Swagger documents only the REST API (/api/...), not the MVC pages.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.DocInclusionPredicate((_, api) => api.RelativePath?.StartsWith("api/") == true);
});

// ---- MCP server -------------------------------------------------------------------------------
// Clients authenticate with "Authorization: Bearer <personal access token>" (created on the MCP access tokens page).
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthenticationHandler>(McpAuth.Scheme, null);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpAuth.Policy, policy => policy
        .AddAuthenticationSchemes(McpAuth.Scheme)
        .RequireAuthenticatedUser());

builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<WetClinicTools>();

var app = builder.Build();

// Apply migrations and seed roles, admin and demo data.
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// The site is in English: fixing the culture makes "4.2" (weight) and dates parse the same on every PC,
// regardless of the Windows regional settings.
var supportedCultures = new[] { "en-US" };
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("en-US")
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures));

app.UseSwagger();
app.UseSwaggerUI(options => options.DocumentTitle = "WetClinic API");

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// The MCP endpoint is only reachable with a valid access token.
app.MapMcp("/mcp").RequireAuthorization(McpAuth.Policy);

app.Run();
