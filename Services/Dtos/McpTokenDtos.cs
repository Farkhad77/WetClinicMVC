namespace WetClinicMVC.Services.Dtos;

public record McpTokenDto(
    int Id,
    string Name,
    string TokenPrefix,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? LastUsedAt,
    bool IsActive);

/// <summary>Returned once, right after creation. <see cref="Token"/> cannot be read again later.</summary>
public record CreatedMcpTokenDto(int Id, string Name, string Token, DateTime ExpiresAt);

/// <summary>Who a valid token belongs to.</summary>
public record McpTokenPrincipal(string UserId, string UserName, IReadOnlyList<string> Roles);
