using System.Security.Claims;
using DigitalTwinWarehouse.Api.Domain.Accounts;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DigitalTwinWarehouse.Api.Controllers;

[ApiController]
[Route("session")]
public sealed class SessionController(WarehouseDbContext db) : ControllerBase
{
    private static readonly PasswordHasher<WarehouseUser> Hasher = new();
    private static readonly string DummyHash =
        Hasher.HashPassword(new WarehouseUser(), Guid.NewGuid().ToString());

    public sealed record LoginRequest(string UserId, string Password);
    public sealed record SessionUser(string UserId, string[] Roles);

    [HttpGet]
    public SessionUser Get() => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        User.FindAll(ClaimTypes.Role).Select(role => role.Value).ToArray());

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<ActionResult<SessionUser>> Login(LoginRequest body, CancellationToken cancellationToken)
    {
        if (body.UserId.Length > 64 || body.Password.Length > 256)
        {
            return Unauthorized();
        }

        var userId = body.UserId.Trim().ToUpperInvariant();
        var account = await db.Users.Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);
        var result = Hasher.VerifyHashedPassword(
            account ?? new WarehouseUser(),
            account?.PasswordHash ?? DummyHash,
            body.Password);

        if (account is null || result == PasswordVerificationResult.Failed)
        {
            return Unauthorized();
        }

        var roles = account.Roles.Select(role => role.Role).ToArray();
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, account.UserId) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        return new SessionUser(account.UserId, roles);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
