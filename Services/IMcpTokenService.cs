using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public interface IMcpTokenService
{
    /// <summary>Creates a token for the user. The plain token is only in the result of this call.</summary>
    Task<ServiceResult<CreatedMcpTokenDto>> CreateAsync(string userId, string name);

    /// <summary>The user's own tokens (never the token values), newest first.</summary>
    Task<IReadOnlyList<McpTokenDto>> ListAsync(string userId);

    /// <summary>Revokes one of the user's own tokens.</summary>
    Task<ServiceResult> RevokeAsync(string userId, int tokenId);

    /// <summary>Returns the owner of a valid (not expired, not revoked) token, otherwise null.</summary>
    Task<McpTokenPrincipal?> ValidateAsync(string token);
}
