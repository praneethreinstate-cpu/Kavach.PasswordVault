using Kavach.PassswordVault.Services.Abstractions;
using Kavach.PasswordVault.Domain.Entities;
using Kavach.PasswordVault.Infrastructure.Data;
using Kavach.PasswordVault.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
namespace Kavach.PasswordVault.Infrastructure.Repositories;
public sealed class PasswordRepository(PasswordVaultDbContext db):IPasswordRepository
{
 public async Task<(IReadOnlyList<PasswordRecord> Items,bool HasMore)> GetPageAsync(Guid userId,string? cursor,int limit,CancellationToken ct){var q=db.Passwords.AsNoTracking().Where(x=>x.UserId==userId);if(!string.IsNullOrWhiteSpace(cursor)){Cursor c;try{c=JsonSerializer.Deserialize<Cursor>(Encoding.UTF8.GetString(Convert.FromBase64String(cursor)))??throw new Exception();}catch{throw new ArgumentException("Invalid cursor.");}q=q.Where(x=>x.CreatedAt<c.CreatedAt||(x.CreatedAt==c.CreatedAt&&x.Id.CompareTo(c.Id)<0));}var list=await q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Take(limit+1).ToListAsync(ct);var more=list.Count>limit;if(more)list.RemoveAt(list.Count-1);return(list,more);}
 public Task<PasswordRecord?> GetByIdAsync(Guid userId,Guid id,CancellationToken ct)=>db.Passwords.FirstOrDefaultAsync(x=>x.UserId==userId&&x.Id==id,ct);
 public Task<int> CountAsync(Guid userId,CancellationToken ct)=>db.Passwords.CountAsync(x=>x.UserId==userId,ct);
 public async Task AddAsync(PasswordRecord record,CancellationToken ct)=>await db.Passwords.AddAsync(record,ct);
 public Task SaveChangesAsync(CancellationToken ct)=>db.SaveChangesAsync(ct);
 public async Task AddAuditAsync(VaultAuditEvent audit,CancellationToken ct)=>await db.AuditEvents.AddAsync(audit,ct);
 public Task<bool> ExistsAsync(Guid userId,Guid id,CancellationToken ct)=>db.Passwords.AnyAsync(x=>x.UserId==userId&&x.Id==id,ct);
 private sealed record Cursor(DateTimeOffset CreatedAt,Guid Id);
}
