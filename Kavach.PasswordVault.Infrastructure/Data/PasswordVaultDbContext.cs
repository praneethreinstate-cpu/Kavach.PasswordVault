using Kavach.PasswordVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Kavach.PasswordVault.Infrastructure.Data;
public sealed class PasswordVaultDbContext(DbContextOptions<PasswordVaultDbContext> options):DbContext(options)
{
 public DbSet<PasswordRecord> Passwords=>Set<PasswordRecord>(); public DbSet<VaultAuditEvent> AuditEvents=>Set<VaultAuditEvent>();
 protected override void OnModelCreating(ModelBuilder b){base.OnModelCreating(b);b.Entity<PasswordRecord>(e=>{e.ToTable("PasswordRecords");e.HasKey(x=>x.Id);e.Property(x=>x.WebsiteEncrypted).HasMaxLength(4096).IsRequired();e.Property(x=>x.UsernameEncrypted).HasMaxLength(4096).IsRequired();e.Property(x=>x.PasswordEncrypted).HasMaxLength(8192).IsRequired();e.HasIndex(x=>new{x.UserId,x.CreatedAt,x.Id});e.HasQueryFilter(x=>x.DeletedAt==null);});b.Entity<VaultAuditEvent>(e=>{e.ToTable("VaultAuditEvents");e.HasKey(x=>x.Id);e.Property(x=>x.Action).HasMaxLength(80).IsRequired();e.Property(x=>x.IpAddress).HasMaxLength(64);e.HasIndex(x=>new{x.UserId,x.OccurredAt});});}
}
