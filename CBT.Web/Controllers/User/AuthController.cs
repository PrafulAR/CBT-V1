using System.Security.Claims;
using CBT.Web.Data;
using CBT.Web.Data.Entities;
using CBT.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.User;

[Route("user")]
public sealed class AuthController : Controller
{
    private readonly CbtDbContext _db;
    private readonly PasswordService _passwords;

    public AuthController(CbtDbContext db, PasswordService passwords)
    {
        _db = db;
        _passwords = passwords;
    }

    [HttpGet("register")]
    [AllowAnonymous]
    public IActionResult Register() => View("~/Views/User/Auth/Register.cshtml");

    [HttpGet("/guest/register")]
    [AllowAnonymous]
    public IActionResult GuestRegister() => View("~/Views/Guest/Auth/Register.cshtml");

    public sealed record RegisterRequest(string FullName, string Username, string Password, string? Email);

    [HttpPost("register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterPost([FromForm] RegisterRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(req.Password))
        {
            ModelState.AddModelError("", "Full name, username and password are required.");
            return View("~/Views/User/Auth/Register.cshtml");
        }

        var existingUser = await _db.UserAccounts.FirstOrDefaultAsync(x => x.Username == username);
        if (existingUser is not null)
        {
            var guestRoleIdExisting = await _db.Roles.Where(r => r.RoleCode == "GUEST").Select(r => r.RoleId).FirstAsync();
            var existingGuestRole = await _db.UserRoles.FirstOrDefaultAsync(x => x.UserId == existingUser.UserId && x.RoleId == guestRoleIdExisting);

            if (existingGuestRole is null)
            {
                ModelState.AddModelError("", "Username already exists.");
                return View("~/Views/User/Auth/Register.cshtml");
            }

            if (existingGuestRole.IsActive)
            {
                ModelState.AddModelError("", "Username already exists.");
                return View("~/Views/User/Auth/Register.cshtml");
            }

            var (rehash, resalt) = _passwords.HashPassword(req.Password);
            existingUser.FullName = req.FullName.Trim();
            existingUser.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
            existingUser.PasswordHash = rehash;
            existingUser.PasswordSalt = resalt;
            existingUser.IsActive = true;
            existingGuestRole.IsActive = false;
            existingGuestRole.AssignedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["UserSuccess"] = "Guest registration resubmitted. You can login only after admin approval.";
            return Redirect("/guest/login");
        }

        var (hash, salt) = _passwords.HashPassword(req.Password);
        var user = new UserAccount
        {
            FullName = req.FullName.Trim(),
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        _db.UserAccounts.Add(user);
        await _db.SaveChangesAsync();

        var guestRoleId = await _db.Roles.Where(r => r.RoleCode == "GUEST").Select(r => r.RoleId).FirstAsync();
        _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = guestRoleId, AssignedAtUtc = DateTime.UtcNow, IsActive = false });
        await _db.SaveChangesAsync();

        TempData["UserSuccess"] = "Registration successful. Guest access is pending admin approval.";
        return Redirect("/guest/login");
    }

    [HttpPost("/guest/register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GuestRegisterPost([FromForm] RegisterRequest req) => RegisterPost(req);

    [HttpGet("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login()
    {
        var redirect = await RedirectAuthenticatedUserAsync();
        return redirect ?? View("~/Views/User/Auth/Login.cshtml");
    }

    [HttpGet("/guest/login")]
    [AllowAnonymous]
    public async Task<IActionResult> GuestLogin()
    {
        var redirect = await RedirectAuthenticatedUserAsync("guest");
        return redirect ?? View("~/Views/Guest/Auth/Login.cshtml");
    }

    [HttpGet("/faculty/login")]
    [AllowAnonymous]
    public async Task<IActionResult> FacultyLogin()
    {
        var redirect = await RedirectAuthenticatedUserAsync("faculty");
        return redirect ?? View("~/Views/Faculty/Auth/Login.cshtml");
    }

    [HttpGet("/faculty/register")]
    [AllowAnonymous]
    public IActionResult FacultyRegister() => View("~/Views/Faculty/Auth/Register.cshtml");

    public sealed record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginPost([FromForm] LoginRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.Username == username && x.IsActive);
        if (user is null || !_passwords.Verify(req.Password ?? "", user.PasswordHash, user.PasswordSalt))
        {
            ModelState.AddModelError("", "Invalid username or password.");
            return View("~/Views/User/Auth/Login.cshtml");
        }

        var roles = await (from ur in _db.UserRoles
                           join r in _db.Roles on ur.RoleId equals r.RoleId
                           where ur.UserId == user.UserId && ur.IsActive && r.IsActive
                           select r.RoleCode).ToListAsync();
        if (roles.Count == 0)
        {
            ModelState.AddModelError("", "No active role is assigned to this user.");
            return View("~/Views/User/Auth/Login.cshtml");
        }

        var role = roles.Contains("FACULTY") ? "faculty" : "guest";
        await SignInAsync(user, role);
        return role == "faculty" ? Redirect("/faculty/dashboard") : Redirect("/guest/dashboard");
    }

    [HttpPost("/guest/login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuestLoginPost([FromForm] LoginRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.Username == username && x.IsActive);
        if (user is null || !_passwords.Verify(req.Password ?? "", user.PasswordHash, user.PasswordSalt))
        {
            ModelState.AddModelError("", "Invalid username or password.");
            return View("~/Views/Guest/Auth/Login.cshtml");
        }

        var guestRole = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.RoleId
                               where ur.UserId == user.UserId && r.RoleCode == "GUEST" && r.IsActive
                               select ur).FirstOrDefaultAsync();
        if (guestRole is null)
        {
            ModelState.AddModelError("", "This account is not assigned Guest role.");
            return View("~/Views/Guest/Auth/Login.cshtml");
        }
        if (!guestRole.IsActive)
        {
            ModelState.AddModelError("", "Your guest registration is pending admin approval or has been rejected.");
            return View("~/Views/Guest/Auth/Login.cshtml");
        }

        await SignInAsync(user, "guest");
        return Redirect("/guest/dashboard");
    }

    [HttpPost("/faculty/login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FacultyLoginPost([FromForm] LoginRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.Username == username && x.IsActive);
        if (user is null || !_passwords.Verify(req.Password ?? "", user.PasswordHash, user.PasswordSalt))
        {
            ModelState.AddModelError("", "Invalid username or password.");
            return View("~/Views/Faculty/Auth/Login.cshtml");
        }

        var facultyRole = await (from ur in _db.UserRoles
                                 join r in _db.Roles on ur.RoleId equals r.RoleId
                                 where ur.UserId == user.UserId && r.RoleCode == "FACULTY" && r.IsActive
                                 select ur).FirstOrDefaultAsync();
        if (facultyRole is null)
        {
            ModelState.AddModelError("", "This account is not assigned Faculty role.");
            return View("~/Views/Faculty/Auth/Login.cshtml");
        }
        if (!facultyRole.IsActive)
        {
            ModelState.AddModelError("", "Your faculty registration is still in approval stage. Please wait for admin approval.");
            return View("~/Views/Faculty/Auth/Login.cshtml");
        }

        await SignInAsync(user, "faculty");
        return Redirect("/faculty/dashboard");
    }

    [HttpPost("/faculty/register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FacultyRegisterPost([FromForm] RegisterRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(req.Password))
        {
            ModelState.AddModelError("", "Full name, username and password are required.");
            return View("~/Views/Faculty/Auth/Register.cshtml");
        }

        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.Username == username);
        var facultyRoleId = await _db.Roles.Where(r => r.RoleCode == "FACULTY").Select(r => r.RoleId).FirstAsync();
        if (user is not null)
        {
            var (rehash, resalt) = _passwords.HashPassword(req.Password);
            user.FullName = req.FullName.Trim();
            user.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
            user.PasswordHash = rehash;
            user.PasswordSalt = resalt;
            user.IsActive = true;

            var existingFacultyRole = await _db.UserRoles.FirstOrDefaultAsync(x => x.UserId == user.UserId && x.RoleId == facultyRoleId);
            if (existingFacultyRole is null)
            {
                _db.UserRoles.Add(new UserRole
                {
                    UserId = user.UserId,
                    RoleId = facultyRoleId,
                    AssignedAtUtc = DateTime.UtcNow,
                    IsActive = false
                });
            }
            else
            {
                existingFacultyRole.IsActive = false;
                existingFacultyRole.AssignedAtUtc = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync();
            TempData["FacultyPending"] = "Faculty registration resubmitted. You can login only after admin approval.";
            return Redirect("/faculty/login");
        }

        var (hash, salt) = _passwords.HashPassword(req.Password);
        user = new UserAccount
        {
            FullName = req.FullName.Trim(),
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        _db.UserAccounts.Add(user);
        await _db.SaveChangesAsync();
        _db.UserRoles.Add(new UserRole
        {
            UserId = user.UserId,
            RoleId = facultyRoleId,
            AssignedAtUtc = DateTime.UtcNow,
            IsActive = false
        });
        await _db.SaveChangesAsync();

        TempData["FacultyPending"] = "Faculty registration submitted. You can login only after admin approval.";
        return Redirect("/faculty/login");
    }

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = "UserCookie")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("UserCookie");
        return Redirect("/");
    }

    private async Task<(UserAccount? user, List<string>? roles, string? invalidMessage)> ValidateUserAsync(LoginRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.Username == username && x.IsActive);
        if (user is null || !_passwords.Verify(req.Password ?? "", user.PasswordHash, user.PasswordSalt))
        {
            return (null, null, "Invalid username or password.");
        }

        var roles = await (from ur in _db.UserRoles
                           join r in _db.Roles on ur.RoleId equals r.RoleId
                           where ur.UserId == user.UserId && ur.IsActive && r.IsActive
                           select r.RoleCode).ToListAsync();
        if (roles.Count == 0)
        {
            return (null, null, "No active role is assigned to this user.");
        }

        return (user, roles, null);
    }

    private async Task SignInAsync(UserAccount user, string role)
    {
        user.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new("sub", user.UserId.ToString()),
            new("name", user.FullName),
            new("role", role),
            new(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, "UserCookie");
        await HttpContext.SignInAsync("UserCookie", new ClaimsPrincipal(identity));
    }

    private async Task<IActionResult?> RedirectAuthenticatedUserAsync(string? requiredRole = null)
    {
        var result = await HttpContext.AuthenticateAsync("UserCookie");
        if (!result.Succeeded || result.Principal is null)
        {
            return null;
        }

        var role = result.Principal.FindFirst("role")?.Value
                   ?? result.Principal.FindFirst(ClaimTypes.Role)?.Value;
        if (string.IsNullOrWhiteSpace(role))
        {
            return null;
        }

        role = role.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(requiredRole) &&
            !string.Equals(role, requiredRole, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return role == "faculty"
            ? Redirect("/faculty/dashboard")
            : role == "guest"
                ? Redirect("/guest/dashboard")
                : null;
    }
}

