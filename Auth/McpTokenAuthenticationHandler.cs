using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using WetClinicMVC.Services;

namespace WetClinicMVC.Auth;

public static class McpAuth
{
    public const string Scheme = "McpToken";
    public const string Policy = "McpPolicy";
}

/// <summary>
/// Authenticates "Authorization: Bearer wc_..." with a personal access token created on the profile page.
/// The result is a normal ClaimsPrincipal (user id, name, roles), so the services see the same kind of user
/// as with the login cookie.
/// </summary>
public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public McpTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (string.IsNullOrEmpty(header) || !header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = header[prefix.Length..].Trim();
        var tokens = Context.RequestServices.GetRequiredService<IMcpTokenService>();
        var principal = await tokens.ValidateAsync(token);
        if (principal is null)
            return AuthenticateResult.Fail("Invalid, expired or revoked token.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, principal.UserId),
            new(ClaimTypes.Name, principal.UserName)
        };
        claims.AddRange(principal.Roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
