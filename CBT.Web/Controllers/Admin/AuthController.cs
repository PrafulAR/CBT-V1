using System.Security.Claims;
using CBT.Web.Data;
using CBT.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Admin;

[Route("admin")]
public sealed class AuthController : Controller
{
    private readonly CbtDbContext _db;
    private readonly PasswordService _passwords;

    public AuthController(CbtDbContext db, PasswordService passwords)
    {
        _db = db;
        _passwords = passwords;
    }

    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login() => View("~/Views/Admin/Auth/Login.cshtml");

    public sealed record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginPost([FromForm] LoginRequest req)
    {
        var username = (req.Username ?? "").Trim();
        var admin = await _db.Admins.SingleOrDefaultAsync(a => a.Username == username && a.IsActive);
        if (admin is null || !_passwords.Verify(req.Password ?? "", admin.PasswordHash, admin.PasswordSalt))
        {
            ModelState.AddModelError("", "Invalid username or password.");
            return View("~/Views/Admin/Auth/Login.cshtml");
        }

        admin.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new("sub", admin.AdminId.ToString()),
            new("role", "admin"),
            new("name", admin.Username)
        };

        var identity = new ClaimsIdentity(claims, "AdminCookie");
        await HttpContext.SignInAsync("AdminCookie", new ClaimsPrincipal(identity));
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost("logout")]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("AdminCookie");
        return RedirectToAction("Login");
    }
}

