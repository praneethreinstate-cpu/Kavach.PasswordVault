using Kavach.PassswordVault.Services.Abstractions;
using Kavach.PasswordVault.Domain.Contracts;
using Kavach.PasswordVault.Domain.Entities;
using Kavach.PasswordVault.Services.Abstractions;
using System.Text;
using System.Text.Json;
namespace Kavach.PasswordVault.Services.Services;

public sealed class PasswordService(IPasswordRepository repository, ISecretProtector protector, IStepUpTokenValidator stepUp) : IPasswordService
{
    public async Task<PasswordListResponse> ListAsync(Guid userId, string? query, int limit, string? cursor, CancellationToken ct)
    {
        if (limit is < 1 or > 100) throw new ArgumentException("Limit must be between 1 and 100.");
        var (rows, hasMore) = await repository.GetPageAsync(userId, cursor, Math.Clamp(limit * 5, 100, 500), ct);
        var filtered = rows.Select(ToMetadata).Where(x => string.IsNullOrWhiteSpace(query) || x.Website.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Username.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(limit + 1).ToList();
        var more = filtered.Count > limit; if (more) filtered.RemoveAt(filtered.Count - 1);
        var lastRow = rows.FirstOrDefault(x => x.Id == filtered[^1].Id);
        var next = more && filtered.Count > 0 && lastRow is not null ? EncodeCursor(lastRow) : null;
        return new PasswordListResponse(filtered, new PaginationResponse(next));
    }
    public async Task<PasswordMetadataResponse> CreateAsync(Guid userId, CreatePasswordRequest request, CancellationToken ct)
    {
        Validate(request.Website, request.Username, request.Password);
        if (await repository.CountAsync(userId, ct) >= 1000) throw new InvalidOperationException("PLAN_LIMIT");
        var now = DateTimeOffset.UtcNow; var entity = new PasswordRecord { Id = Guid.NewGuid(), UserId = userId, WebsiteEncrypted = protector.Protect(request.Website.Trim()), UsernameEncrypted = protector.Protect(request.Username.Trim()), PasswordEncrypted = protector.Protect(request.Password.Trim()), Version = 1, CreatedAt = now, UpdatedAt = now };
        await repository.AddAsync(entity, ct); await repository.SaveChangesAsync(ct); return ToMetadata(entity);
    }
    public async Task<PasswordMetadataResponse?> GetAsync(Guid userId, Guid id, CancellationToken ct) { var x = await repository.GetByIdAsync(userId, id, ct); return x is null ? null : ToMetadata(x); }
    public async Task<string?> RevealAsync(Guid userId, Guid id, string token, string? ip, CancellationToken ct)
    {
        if (!stepUp.IsValid(token, userId)) throw new UnauthorizedAccessException("STEP_UP_REQUIRED");
        var x = await repository.GetByIdAsync(userId, id, ct); if (x is null) return null;
        await repository.AddAuditAsync(new VaultAuditEvent { UserId = userId, PasswordRecordId = id, Action = "PASSWORD_REVEALED", OccurredAt = DateTimeOffset.UtcNow, IpAddress = ip }, ct);
        await repository.SaveChangesAsync(ct); return protector.Unprotect(x.PasswordEncrypted);
    }
    public async Task<PasswordMetadataResponse?> UpdateAsync(Guid userId, Guid id, int? ifMatch, UpdatePasswordRequest request, CancellationToken ct)
    {
        var x = await repository.GetByIdAsync(userId, id, ct); if (x is null) return null;
        if (ifMatch is null || ifMatch.Value != x.Version) throw new InvalidOperationException("VERSION_CONFLICT");
        if (request.Website is not null) { if (string.IsNullOrWhiteSpace(request.Website) || request.Website.Length > 500) throw new ArgumentException("Invalid website."); x.WebsiteEncrypted = protector.Protect(request.Website.Trim()); }
        if (request.Username is not null) { if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 256) throw new ArgumentException("Invalid username."); x.UsernameEncrypted = protector.Protect(request.Username.Trim()); }
        if (request.Password is not null) { if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length > 4096) throw new ArgumentException("Invalid password."); x.PasswordEncrypted = protector.Protect(request.Password.Trim()); }
        x.Version++; x.UpdatedAt = DateTimeOffset.UtcNow; await repository.SaveChangesAsync(ct); return ToMetadata(x);
    }
    public async Task<bool> DeleteAsync(Guid userId, Guid id, int? ifMatch, CancellationToken ct)
    { var x = await repository.GetByIdAsync(userId, id, ct); if (x is null) return false; if (ifMatch is null || ifMatch.Value != x.Version) throw new InvalidOperationException("VERSION_CONFLICT"); x.DeletedAt = DateTimeOffset.UtcNow; await repository.SaveChangesAsync(ct); return true; }
    private PasswordMetadataResponse ToMetadata(PasswordRecord x) => new(x.Id, protector.Unprotect(x.WebsiteEncrypted), protector.Unprotect(x.UsernameEncrypted), x.Version);
    private static void Validate(string website, string username, string password) { if (string.IsNullOrWhiteSpace(website) || website.Length > 500) throw new ArgumentException("Website is required and must be at most 500 characters."); if (string.IsNullOrWhiteSpace(username) || username.Length > 256) throw new ArgumentException("Username is required and must be at most 256 characters."); if (string.IsNullOrWhiteSpace(password) || password.Length > 4096) throw new ArgumentException("Password is required and must be at most 4096 characters."); }
    private static string EncodeCursor(PasswordRecord x) => Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new Cursor(x.CreatedAt, x.Id))));
    private sealed record Cursor(DateTimeOffset CreatedAt, Guid Id);
}