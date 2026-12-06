using Kavach.PassswordVault.Services.Abstractions;
using Kavach.PasswordVault.Infrastructure;
using Kavach.PasswordVault.Infrastructure.Data;
using Kavach.PasswordVault.Infrastructure.Repositories;
using Kavach.PasswordVault.Infrastructure.Security;
using Kavach.PasswordVault.Middleware;
using Kavach.PasswordVault.Services.Abstractions;
using Kavach.PasswordVault.Services.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Get current environment
var env = builder.Environment;

// ===== SERVICES REGISTRATION =====

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ===== SWAGGER CONFIGURATION =====
var enableSwagger = builder.Configuration.GetValue<bool>("Features:EnableSwagger");
if (enableSwagger)
{
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new()
        {
            Title = "Kavach Password Vault API",
            Version = "v1",
            Description = $"Password Vault endpoints - Environment: {env.EnvironmentName}"
        });
        c.AddSecurityDefinition("Bearer", new()
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "Access token - Obtain from /api/auth/test-token in Dev/Mock"
        });
        c.AddSecurityRequirement(new()
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });
}

// ===== DATABASE CONFIGURATION =====
var conn = builder.Configuration.GetConnectionString("PasswordVaultDb")
    ?? throw new InvalidOperationException("ConnectionStrings:PasswordVaultDb is required.");


// Use SQL Server for other environments
builder.Services.AddDbContext<PasswordVaultDbContext>(o =>
    o.UseSqlServer(conn));


// ===== DEPENDENCY INJECTION REGISTRATION =====

// Repository & Service (Scoped - new instance per request)
builder.Services.AddScoped<IPasswordRepository, PasswordRepository>();
builder.Services.AddScoped<IPasswordService, PasswordService>();

// ===== ENCRYPTION CONFIGURATION =====
builder.Services.AddSingleton<ISecretProtector>(_ =>
{
    var key = builder.Configuration["Encryption:Key"]
        ?? throw new InvalidOperationException("Encryption:Key is required.");
    var bytes = Convert.FromBase64String(key);
    if (bytes.Length != 32)
        throw new InvalidOperationException("Encryption:Key must be a base64-encoded 32-byte key.");
    return new AesGcmSecretProtector(bytes);
});

// Step-Up Token Validator (Singleton - shared instance)
builder.Services.AddSingleton<IStepUpTokenValidator, JwtStepUpTokenValidator>();

// ===== JWT AUTHENTICATION CONFIGURATION =====
var jwtKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Configure JWT Bearer options based on environment
        if (env.IsDevelopment())
        {
            o.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogWarning($"🔴 Authentication failed: {context.Exception.Message}");
                    return Task.CompletedTask;
                },
                OnTokenValidated = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogDebug("✅ Token validated successfully");
                    return Task.CompletedTask;
                }
            };
        }
    });

// ===== AUTHORIZATION CONFIGURATION =====
builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy("StepUpRequired", policy =>
        policy.RequireAuthenticatedUser());
});

// ===== CORS CONFIGURATION =====
var corsOrigins = builder.Configuration.GetSection("CORS:AllowedOrigins").Get<string[]>();
if (corsOrigins?.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowSpecificOrigins", policy =>
        {
            policy.WithOrigins(corsOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        });
    });
}
else if (!env.IsProduction())
{
    // Allow all origins in non-production environments
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
    });
}

// ===== RESPONSE CACHING CONFIGURATION =====
var cacheEnabled = builder.Configuration.GetValue<bool>("Features:CacheEnabled");
if (cacheEnabled)
{
    builder.Services.AddResponseCaching();
}

// ===== BUILD APPLICATION =====
var app = builder.Build();

// Apply automatic migrations in non-production environments
if (!env.IsProduction())
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<PasswordVaultDbContext>();
        db.Database.EnsureCreated();
        app.Logger.LogInformation("✅ Database ensured created");
    }
}

// ===== MIDDLEWARE PIPELINE CONFIGURATION =====

// 1️⃣ Exception Handling (FIRST)
app.UseMiddleware<ApiExceptionMiddleware>();

// 2️⃣ Swagger UI (BEFORE Auth Bypass - so swagger paths aren't intercepted)
if (enableSwagger)
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Kavach Password Vault API v1");
        c.RoutePrefix = string.Empty;
        c.DefaultModelsExpandDepth(2);
        c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.List);
    });
}

// 3️⃣ Auth Bypass Middleware (AFTER Swagger - so it doesn't interfere)
app.UseMiddleware<DevelopmentAuthBypassMiddleware>();

// 4️⃣ HTTPS Redirection (except Mock environment)
if (!env.IsEnvironment("Mock"))
{
    app.UseHttpsRedirection();
}

// 5️⃣ CORS
if (corsOrigins?.Length > 0)
{
    app.UseCors("AllowSpecificOrigins");
}
else if (!env.IsProduction())
{
    app.UseCors("AllowAll");
}

// 6️⃣ Response Caching
if (cacheEnabled)
{
    app.UseResponseCaching();
}

// 7️⃣ Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// 8️⃣ Map Controllers
app.MapControllers();

// ===== STARTUP LOGGING =====
app.Logger.LogInformation("╔════════════════════════════════════════════════════════════╗");
app.Logger.LogInformation($"║ 🚀 Kavach Password Vault API Started                       ║");
app.Logger.LogInformation($"║ Environment: {env.EnvironmentName,-42} ║");
app.Logger.LogInformation($"║ JWT Issuer: {builder.Configuration["Jwt:Issuer"],-44} ║");
app.Logger.LogInformation($"║ Database: {(env.IsEnvironment("Mock") ? "In-Memory (Mock)" : "SQL Server"),-45} ║");
app.Logger.LogInformation($"║ Swagger: {(enableSwagger ? "✅ Enabled" : "❌ Disabled"),-46} ║");
app.Logger.LogInformation($"║ CORS: {(corsOrigins?.Length > 0 ? "Restricted" : "Permissive"),-50} ║");
app.Logger.LogInformation($"║ Response Caching: {(cacheEnabled ? "✅ Enabled" : "❌ Disabled"),-41} ║");
app.Logger.LogInformation("╚════════════════════════════════════════════════════════════╝");

if (env.IsEnvironment("Mock"))
{
    app.Logger.LogWarning("⚠️  MOCK MODE ENABLED");
    app.Logger.LogWarning("    • Authentication bypass: ACTIVE");
    app.Logger.LogWarning("    • In-memory database: IN USE");
    app.Logger.LogWarning("    • All features available for testing");
}

if (env.IsDevelopment())
{
    app.Logger.LogWarning("⚠️  DEVELOPMENT MODE ENABLED");
    app.Logger.LogWarning("    • Authentication bypass: ACTIVE");
    app.Logger.LogWarning("    • Detailed error logging: ENABLED");
    app.Logger.LogWarning("    • Swagger UI: AVAILABLE");
}

if (!env.IsProduction())
{
    app.Logger.LogInformation("📝 Swagger UI: http://localhost:5000");
    app.Logger.LogInformation("📝 Test Token Endpoint: POST /api/auth/test-token");
    app.Logger.LogInformation("📝 Step-Up Token Endpoint: POST /api/auth/step-up-token");
    app.Logger.LogInformation("📝 Health Check: GET /api/password/health");
}

if (env.IsProduction())
{
    app.Logger.LogCritical("🔒 PRODUCTION MODE ACTIVE - Ensure all security measures are in place!");
}

// ===== START APPLICATION =====
app.Run();

public partial class Program { }