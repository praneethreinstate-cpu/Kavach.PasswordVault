using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Kavach.PasswordVault.Services.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
namespace Kavach.PasswordVault.Infrastructure.Security;

public sealed class JwtStepUpTokenValidator(IConfiguration config) : IStepUpTokenValidator
{
    public bool IsValid(string token, Guid userId)
    {
        try
        {
            // Validate configuration
            var signingKey = config["StepUp:SigningKey"];
            var issuer = config["StepUp:Issuer"];
            var audience = config["StepUp:Audience"];

            if (string.IsNullOrEmpty(signingKey) ||
                string.IsNullOrEmpty(issuer) ||
                string.IsNullOrEmpty(audience))
            {
                return false;
            }

            // Validate key length (minimum 32 bytes for HS256)
            if (Encoding.UTF8.GetByteCount(signingKey) < 32)
            {
                return false;
            }

            var handler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            var principal = handler.ValidateToken(token, validationParameters, out _);

            // Extract and validate subject claim
            var subjectClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst("sub")?.Value;
            if (!Guid.TryParse(subjectClaim, out var sub))
            {
                return false;
            }

            // Verify user ID matches
            if (sub != userId)
            {
                return false;
            }

            // Verify required scope is present
            var scopeClaim = principal.FindFirst("scope")?.Value;
            if (string.IsNullOrEmpty(scopeClaim))
            {
                return false;
            }

            var requiredScope = "vault:reveal";
            var hasRequiredScope = scopeClaim
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Contains(requiredScope);

            return hasRequiredScope;
        }
        catch
        {
            return false;
        }
    }
}