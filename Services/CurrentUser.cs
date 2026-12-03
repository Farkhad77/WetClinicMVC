namespace WetClinicMVC.Services;

/// <summary>
/// The person calling a service. MVC builds it from the login cookie, the REST API from the
/// login, and the MCP server from the personal access token, so every entry point goes through
/// the same authorization rules.
/// </summary>
public record CurrentUser(string UserId, bool IsAdmin);
