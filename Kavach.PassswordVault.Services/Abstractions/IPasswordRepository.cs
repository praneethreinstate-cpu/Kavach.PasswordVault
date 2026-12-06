using Kavach.PasswordVault.Domain.Entities;
namespace Kavach.PassswordVault.Services.Abstractions;
public interface IPasswordRepository
{
    Task<(IReadOnlyList<PasswordRecord> Items, bool HasMore)> GetPageAsync(Guid userId, string? cursor, int limit, CancellationToken ct);
    Task<PasswordRecord?> GetByIdAsync(Guid userId, Guid id, CancellationToken ct);
    Task<int> CountAsync(Guid userId, CancellationToken ct);
    Task AddAsync(PasswordRecord record, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    Task AddAuditAsync(VaultAuditEvent audit, CancellationToken ct);
    Task<bool> ExistsAsync(Guid userId, Guid id, CancellationToken ct);
}
