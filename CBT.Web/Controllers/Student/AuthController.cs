using System.Security.Claims;
using CBT.Web.Data;
using CBT.Web.Data.Entities;
using CBT.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Student;

[Route("student")]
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
    public async Task<IActionResult> Register()
    {
        ViewBag.Branches = await _db.Branches
            .Where(b => b.IsActive)
            .OrderBy(b => b.BranchName)
            .ToListAsync();
        return View("~/Views/Student/Auth/Register.cshtml");
    }

    public sealed record RegisterRequest(
        string? RegistrationNo,
        string FullName,
        string? Gender,
        DateTime? DateOfBirth,
        string? Phone,
        string? Email,
        int? BranchId,
        string Username,
        string Password);

    [HttpPost("register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterPost([FromForm] RegisterRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(req.Password))
        {
            ModelState.AddModelError("", "All fields are required.");
            ViewBag.Branches = await _db.Branches.Where(b => b.IsActive).OrderBy(b => b.BranchName).ToListAsync();
            return View("~/Views/Student/Auth/Register.cshtml");
        }

        var exists = await _db.Students.AnyAsync(s => s.Username == username);
        if (exists)
        {
            ModelState.AddModelError("", "Username already exists.");
            ViewBag.Branches = await _db.Branches.Where(b => b.IsActive).OrderBy(b => b.BranchName).ToListAsync();
            return View("~/Views/Student/Auth/Register.cshtml");
        }

        if (req.BranchId.HasValue)
        {
            var branchExists = await _db.Branches.AnyAsync(b => b.BranchId == req.BranchId.Value && b.IsActive);
            if (!branchExists)
            {
                ModelState.AddModelError("", "Selected branch is invalid.");
                ViewBag.Branches = await _db.Branches.Where(b => b.IsActive).OrderBy(b => b.BranchName).ToListAsync();
                return View("~/Views/Student/Auth/Register.cshtml");
            }
        }

        var (hash, salt) = _passwords.HashPassword(req.Password);
        _db.Students.Add(new CBT.Web.Data.Entities.Student
        {
            RegistrationNo = string.IsNullOrWhiteSpace(req.RegistrationNo) ? null : req.RegistrationNo.Trim(),
            FullName = req.FullName.Trim(),
            Gender = string.IsNullOrWhiteSpace(req.Gender) ? null : req.Gender.Trim(),
            DateOfBirth = req.DateOfBirth.HasValue ? DateOnly.FromDateTime(req.DateOfBirth.Value) : null,
            Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim(),
            BranchId = req.BranchId,
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["StudentSuccess"] = "Registration successful. Please login.";
        return Redirect("/student/login");
    }

    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login() => View("~/Views/Student/Auth/Login.cshtml");

    public sealed record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginPost([FromForm] LoginRequest req)
    {
        var username = (req.Username ?? "").Trim().ToLowerInvariant();
        var student = await _db.Students.SingleOrDefaultAsync(s => s.Username == username && s.IsActive);
        if (student is null || !_passwords.Verify(req.Password ?? "", student.PasswordHash, student.PasswordSalt))
        {
            ModelState.AddModelError("", "Invalid username or password.");
            return View("~/Views/Student/Auth/Login.cshtml");
        }

        student.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new("sub", student.StudentId.ToString()),
            new("role", "student"),
            new("name", student.FullName)
        };

        var identity = new ClaimsIdentity(claims, "StudentCookie");
        await HttpContext.SignInAsync("StudentCookie", new ClaimsPrincipal(identity));
        return RedirectToAction("Index", "Portal");
    }

    [HttpPost("logout")]
    [Authorize(Policy = "StudentOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("StudentCookie");
        return Redirect("/");
    }
}

