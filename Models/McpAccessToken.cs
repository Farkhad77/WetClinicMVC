using System.ComponentModel.DataAnnotations;

namespace WetClinicMVC.Models;

/// <summary>
/// A personal access token for the MCP server. Only the SHA-256 hash is stored; the token itself
/// is shown to the user once, when it is created.
/// </summary>
public class McpAccessToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>First characters of the token, so the user can recognise it in the list.</summary>
    [StringLength(16)]
    public string TokenPrefix { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
