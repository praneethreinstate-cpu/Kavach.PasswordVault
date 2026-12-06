using Kavach.PasswordVault.Domain.Contracts;
namespace Kavach.PasswordVault.Services.Abstractions;
public interface IPasswordService
{
 Task<PasswordListResponse> ListAsync(Guid userId,string? query,int limit,string? cursor,CancellationToken ct);
 Task<PasswordMetadataResponse> CreateAsync(Guid userId,CreatePasswordRequest request,CancellationToken ct);
 Task<PasswordMetadataResponse?> GetAsync(Guid userId,Guid id,CancellationToken ct);
 Task<string?> RevealAsync(Guid userId,Guid id,string stepUpToken,string? ip,CancellationToken ct);
 Task<PasswordMetadataResponse?> UpdateAsync(Guid userId,Guid id,int? ifMatch,UpdatePasswordRequest request,CancellationToken ct);
 Task<bool> DeleteAsync(Guid userId,Guid id,int? ifMatch,CancellationToken ct);
}
