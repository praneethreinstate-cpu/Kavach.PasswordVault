namespace Kavach.PasswordVault.Domain.Entities;

public sealed class VaultAuditEvent
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PasswordRecordId { get; set; }
    public string Action { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public string? IpAddress { get; set; }
}
