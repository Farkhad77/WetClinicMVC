using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WetClinicMVC.Data;
using WetClinicMVC.Models;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.Services;

public class McpTokenService : IMcpTokenService
{
    private const int MaxActiveTokensPerUser = 5;
    private const int LifetimeDays = 90;
    private const string TokenPrefix = "wc_";

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly TimeProvider _time;

    public McpTokenService(ApplicationDbContext db, UserManager<ApplicationUser> users, TimeProvider time)
    {
        _db = db;
        _users = users;
        _time = time;
    }

    private DateTime Now() => _time.GetLocalNow().DateTime;

    private static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    public async Task<ServiceResult<CreatedMcpTokenDto>> CreateAsync(string userId, string name)
    {
        name = (name ?? string.Empty).Trim();
        if (name.Length == 0)
            return ServiceResult<CreatedMcpTokenDto>.Failure("Give the token a name, e.g. \"Claude Desktop\".");
        if (name.Length > 80)
            return ServiceResult<CreatedMcpTokenDto>.Failure("The name can be at most 80 characters.");

        var now = Now();
        var active = await _db.McpAccessTokens
            .CountAsync(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now);
        if (active >= MaxActiveTokensPerUser)
            return ServiceResult<CreatedMcpTokenDto>.Failure(
                $"You already have {MaxActiveTokensPerUser} active tokens. Revoke one first.");

        var token = TokenPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        var entity = new McpAccessToken
        {
            UserId = userId,
            Name = name,
            TokenHash = Hash(token),
            TokenPrefix = token[..10],
            CreatedAt = now,
            ExpiresAt = now.AddDays(LifetimeDays)
        };
        _db.McpAccessTokens.Add(entity);
        await _db.SaveChangesAsync();

        return ServiceResult<CreatedMcpTokenDto>.Success(
            new CreatedMcpTokenDto(entity.Id, entity.Name, token, entity.ExpiresAt));
    }

    public async Task<IReadOnlyList<McpTokenDto>> ListAsync(string userId)
    {
        var now = Now();
        return await _db.McpAccessTokens.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new McpTokenDto(
                t.Id, t.Name, t.TokenPrefix, t.CreatedAt, t.ExpiresAt, t.LastUsedAt,
                t.RevokedAt == null && t.ExpiresAt > now))
            .ToListAsync();
    }

    public async Task<ServiceResult> RevokeAsync(string userId, int tokenId)
    {
        // Filtering by UserId means another user's token id is simply "not found".
        var token = await _db.McpAccessTokens.FirstOrDefaultAsync(t => t.Id == tokenId && t.UserId == userId);
        if (token is null)
            return ServiceResult.NotFound("Token not found.");

        if (token.RevokedAt is null)
        {
            token.RevokedAt = Now();
            await _db.SaveChangesAsync();
        }
        return ServiceResult.Success();
    }

    public async Task<McpTokenPrincipal?> ValidateAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 200)
            return null;

        var hash = Hash(token.Trim());
        var now = Now();

        var record = await _db.McpAccessTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null && t.ExpiresAt > now);
        if (record?.User is null)
            return null;

        // Avoid a database write on every single MCP call.
        if (record.LastUsedAt is null || now - record.LastUsedAt.Value > TimeSpan.FromMinutes(1))
        {
            record.LastUsedAt = now;
            await _db.SaveChangesAsync();
        }

        var roles = await _users.GetRolesAsync(record.User);
        return new McpTokenPrincipal(record.UserId, record.User.UserName ?? record.User.Email ?? "", roles.ToList());
    }
}
