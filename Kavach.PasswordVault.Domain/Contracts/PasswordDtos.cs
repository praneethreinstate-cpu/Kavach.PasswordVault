namespace Kavach.PasswordVault.Domain.Contracts;

public sealed record CreatePasswordRequest(string Website, string Username, string Password);
public sealed record UpdatePasswordRequest(string? Website, string? Username, string? Password);
public sealed record PasswordMetadataResponse(Guid Id, string Website, string Username, int Version);
public sealed record RevealPasswordResponse(string Password);
public sealed record PasswordListResponse(IReadOnlyList<PasswordMetadataResponse> Data, PaginationResponse Pagination);
public sealed record PaginationResponse(string? NextCursor);
public sealed record ApiError(string Code, string Message, Guid RequestId);
public sealed record ApiErrorEnvelope(ApiError Error);
