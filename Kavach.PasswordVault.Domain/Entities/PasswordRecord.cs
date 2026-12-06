namespace Kavach.PasswordVault.Domain.Entities;

public sealed class PasswordRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string WebsiteEncrypted { get; set; } = string.Empty;
    public string UsernameEncrypted { get; set; } = string.Empty;
    public string PasswordEncrypted { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
