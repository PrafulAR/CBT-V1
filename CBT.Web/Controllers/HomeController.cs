using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CBT.Web.Data;
using CBT.Web.Models;

namespace CBT.Web.Controllers;

public class HomeController : Controller
{
    private readonly CbtDbContext _db;

    public HomeController(CbtDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var config = await _db.TblConfigs
            .AsNoTracking()
            .OrderByDescending(x => x.Slno)
            .FirstOrDefaultAsync();

        ViewBag.HomeCompname = string.IsNullOrWhiteSpace(config?.Compname)
            ? "Computer Based Test (CBT) System v1.0"
            : config!.Compname!.Trim();
        ViewBag.HomeTagline = string.IsNullOrWhiteSpace(config?.Tagline)
            ? "LAN Ready - Offline CBT Platform"
            : config!.Tagline!.Trim();
        ViewBag.HomeImagePath = string.IsNullOrWhiteSpace(config?.ImagePath)
            ? null
            : config!.ImagePath!.Trim();
        ViewBag.HomeTitleImagePath = string.IsNullOrWhiteSpace(config?.TitleImagePath)
            ? null
            : config!.TitleImagePath!.Trim();

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
