using System.Security.Claims;

namespace Kavach.PasswordVault.Middleware;

/// <summary>
/// Middleware to bypass JWT authentication in development environments.
/// Creates a mock user identity for testing without tokens.
/// </summary>
public sealed class DevelopmentAuthBypassMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DevelopmentAuthBypassMiddleware> _logger;

    public DevelopmentAuthBypassMiddleware(RequestDelegate next, ILogger<DevelopmentAuthBypassMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IWebHostEnvironment env)
    {
        // Only bypass auth in Mock and Development environments
        if (env.IsEnvironment("Mock") || env.IsDevelopment())
        {
            var path = context.Request.Path.Value ?? string.Empty;

            // Skip auth bypass for Swagger, health, and auth endpoints
            // These should work without mock user injection
            if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase) ||
                path.Equals("/api/password/health", StringComparison.OrdinalIgnoreCase))
            {
                // Let these endpoints pass through without auth bypass
                await _next(context);
                return;
            }

            // Create mock user identity if no authentication header present
            if (!context.Request.Headers.ContainsKey("Authorization"))
            {
                // Generate a mock user ID for testing
                var userId = Guid.Parse("00000000-0000-0000-0000-000000000001");

                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Name, "Development User"),
                    new Claim("scope", "vault:reveal"),
                    new Claim(ClaimTypes.Role, "Admin")
                };

                var identity = new ClaimsIdentity(claims, "Development");
                var principal = new ClaimsPrincipal(identity);
                context.User = principal;

                _logger.LogInformation($"🔓 Auth bypassed in {env.EnvironmentName} - Using mock user: {userId}");
            }
        }

        await _next(context);
    }
}