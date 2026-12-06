using Kavach.PasswordVault.Infrastructure;

namespace Kavach.PasswordVault.Configuration;

public sealed class EnvironmentConfig
{
    public string Environment { get; set; } = string.Empty;
    public ConnectionStringsConfig ConnectionStrings { get; set; } = new();
    public JwtConfig Jwt { get; set; } = new();
    public StepUpConfig StepUp { get; set; } = new();
    public EncryptionConfig Encryption { get; set; } = new();
    public FeaturesConfig Features { get; set; } = new();
    public RateLimitingConfig? RateLimiting { get; set; }
    public CorsConfig? Cors { get; set; }
}

public sealed class ConnectionStringsConfig
{
    public string PasswordVaultDb { get; set; } = string.Empty;
}

public sealed class JwtConfig
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
}

public sealed class StepUpConfig
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
}

public sealed class EncryptionConfig
{
    public string Key { get; set; } = string.Empty;
}

public sealed class FeaturesConfig
{
    public bool EnableSwagger { get; set; }
    public bool EnableDetailedErrors { get; set; }
    public bool CacheEnabled { get; set; }
}

public sealed class RateLimitingConfig
{
    public bool Enabled { get; set; }
    public int RequestsPerMinute { get; set; }
}

public sealed class CorsConfig
{
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}