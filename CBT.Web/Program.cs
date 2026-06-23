using System.Diagnostics;
using System.Security.Claims;
using CBT.Web.Data;
using CBT.Web.Data.Entities;
using CBT.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// -------------------- FIXED PORT --------------------
builder.WebHost.UseUrls("http://localhost:5000");

// -------------------- SERVICES --------------------

builder.Services.AddControllersWithViews();

QuestPDF.Settings.License = LicenseType.Community;

// ✅ FIXED SQLITE PATH (VERY IMPORTANT)
var dbFolder = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "CBTSystem"
);

Directory.CreateDirectory(dbFolder);

var dbPath = Path.Combine(dbFolder, "cbt.db");

builder.Services.AddDbContext<CbtDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

// --------------------

builder.Services.AddSingleton<PasswordService>();

// -------------------- AUTH --------------------

builder.Services
    .AddAuthentication()
    .AddCookie("AdminCookie", options =>
    {
        options.Cookie.Name = "CBT.Admin";
        options.LoginPath = "/admin/login";
        options.AccessDeniedPath = "/admin/login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    })
    .AddCookie("StudentCookie", options =>
    {
        options.Cookie.Name = "CBT.Student";
        options.LoginPath = "/student/login";
        options.AccessDeniedPath = "/student/login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    })
    .AddCookie("UserCookie", options =>
    {
        options.Cookie.Name = "CBT.User";
        options.LoginPath = "/user/login";
        options.AccessDeniedPath = "/user/login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = context =>
            {
                var loginPath = context.Request.Path.StartsWithSegments("/faculty")
                    ? "/faculty/login"
                    : context.Request.Path.StartsWithSegments("/guest")
                        ? "/guest/login"
                        : "/user/login";

                context.Response.Redirect(loginPath);
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = context =>
            {
                var loginPath = context.Request.Path.StartsWithSegments("/faculty")
                    ? "/faculty/login"
                    : context.Request.Path.StartsWithSegments("/guest")
                        ? "/guest/login"
                        : "/user/login";

                context.Response.Redirect(loginPath);
                return Task.CompletedTask;
            }
        };
    });

// -------------------- AUTH POLICIES --------------------

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p =>
    {
        p.AddAuthenticationSchemes("AdminCookie");
        p.RequireAuthenticatedUser();
        p.RequireClaim("role", "admin");
    });

    options.AddPolicy("StudentOnly", p =>
    {
        p.AddAuthenticationSchemes("StudentCookie");
        p.RequireAuthenticatedUser();
        p.RequireClaim("role", "student");
    });

    options.AddPolicy("GuestOnly", p =>
    {
        p.AddAuthenticationSchemes("UserCookie");
        p.RequireAuthenticatedUser();
        p.RequireClaim("role", "guest");
    });

    options.AddPolicy("FacultyOnly", p =>
    {
        p.AddAuthenticationSchemes("UserCookie");
        p.RequireAuthenticatedUser();
        p.RequireClaim("role", "faculty");
    });

    options.AddPolicy("FacultyOrAdmin", p =>
    {
        p.AddAuthenticationSchemes("AdminCookie", "UserCookie");
        p.RequireAuthenticatedUser();
        p.RequireAssertion(ctx =>
            ctx.User.HasClaim("role", "faculty") ||
            ctx.User.HasClaim("role", "admin"));
    });
});

var app = builder.Build();

// -------------------- DB INIT --------------------

using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<CbtDbContext>();

        db.Database.Migrate();

        var requiredRoles = new[]
        {
            new { Code = "ADMIN", Name = "Admin" },
            new { Code = "STUDENT", Name = "Student" },
            new { Code = "FACULTY", Name = "Faculty" },
            new { Code = "GUEST", Name = "Guest" }
        };

        foreach (var requiredRole in requiredRoles)
        {
            var role = await db.Roles.FirstOrDefaultAsync(r => r.RoleCode == requiredRole.Code);
            if (role is null)
            {
                db.Roles.Add(new Role
                {
                    RoleCode = requiredRole.Code,
                    RoleName = requiredRole.Name,
                    IsActive = true
                });
            }
            else
            {
                role.RoleName = requiredRole.Name;
                role.IsActive = true;
            }
        }

        await db.SaveChangesAsync();

        var initial = builder.Configuration.GetSection("Bootstrap:InitialAdmin");
        var username = initial.GetValue<string>("Username");
        var password = initial.GetValue<string>("Password");

        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
        {
            var exists = await db.Admins.AnyAsync(a => a.Username == username);

            if (!exists)
            {
                var passwordService = scope.ServiceProvider.GetRequiredService<PasswordService>();
                var (hash, salt) = passwordService.HashPassword(password);

                db.Admins.Add(new Admin
                {
                    Username = username,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    MustChangePassword = true,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                });

                await db.SaveChangesAsync();
            }
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Database not ready; skipping bootstrap admin seed.");
    }
}

// -------------------- AUTO OPEN BROWSER --------------------

app.Lifetime.ApplicationStarted.Register(() =>
{
    Task.Run(() =>
    {
        Thread.Sleep(2000);

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd",
            Arguments = "/c start http://localhost:5000",
            CreateNoWindow = true
        });
    });
});

// -------------------- PIPELINE --------------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRouting();

app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
