using System.Security.Claims;
using CBT.Web.Data;
using CBT.Web.Data.Entities;
using CBT.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<CbtDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CbtDb")));

builder.Services.AddSingleton<PasswordService>();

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
    });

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
});

var app = builder.Build();

// bootstrap: ensure a default admin exists (LAN offline convenience)
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<CbtDbContext>();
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
        // If DB isn't created yet, don't crash startup. Admin login will work after schema is applied.
        app.Logger.LogWarning(ex, "Database not ready; skipping bootstrap admin seed.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
