namespace Kavach.PasswordVault.Services.Abstractions;
public interface IStepUpTokenValidator { bool IsValid(string token, Guid userId); }
