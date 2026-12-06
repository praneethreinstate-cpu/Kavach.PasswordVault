using Kavach.PasswordVault.Domain.Contracts;
using Kavach.PasswordVault.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Kavach.PasswordVault.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public sealed class PasswordController(IPasswordService service, IWebHostEnvironment env) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
        throw new UnauthorizedAccessException("User ID claim not found in token"));

    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", environment = env.EnvironmentName });
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? query,
        [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null,
        CancellationToken ct = default)
    {
        var result = await service.ListAsync(UserId, query, limit, cursor, ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreatePasswordRequest request,
        CancellationToken ct = default)
    {
        var result = await service.CreateAsync(UserId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct = default)
    {
        var result = await service.GetAsync(UserId, id, ct);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("{id}/reveal")]
    [Authorize(Policy = "StepUpRequired")]
    public async Task<IActionResult> Reveal(
        Guid id,
        [FromHeader(Name = "X-Step-Up-Token")] string? stepUpToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(stepUpToken))
            return BadRequest("Step-up token is required");

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await service.RevealAsync(UserId, id, stepUpToken, ip, ct);
        return result == null ? NotFound() : Ok(new { password = result });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromHeader(Name = "If-Match")] int? ifMatch,
        [FromBody] UpdatePasswordRequest request,
        CancellationToken ct = default)
    {
        var result = await service.UpdateAsync(UserId, id, ifMatch, request, ct);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromHeader(Name = "If-Match")] int? ifMatch,
        CancellationToken ct = default)
    {
        var success = await service.DeleteAsync(UserId, id, ifMatch, ct);
        return success ? NoContent() : NotFound();
    }
}