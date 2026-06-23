using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CBT.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Student;

[Authorize(Policy = "StudentOnly")]
[Route("student")]
public sealed class PortalController : Controller
{
    private readonly CbtDbContext _db;
    public PortalController(CbtDbContext db) { _db = db; }

    [HttpGet("portal")]
    public async Task<IActionResult> Index()
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var now = DateTime.UtcNow;
        var activeSchedules = await _db.ScheduledTests
            .Where(s => s.IsActive && s.StartAtUtc <= now && s.EndAtUtc >= now)
            .OrderBy(s => s.StartAtUtc)
            .ToListAsync();

        var takenScheduleIds = await _db.Tests
            .Where(t => t.StudentId == studentId && t.ScheduledTestId != null)
            .Select(t => t.ScheduledTestId!.Value)
            .Distinct()
            .ToListAsync();

        ViewBag.AvailableSchedules = activeSchedules.Where(s => !takenScheduleIds.Contains(s.ScheduledTestId)).ToList();
        ViewBag.PortalInfo = activeSchedules.Count == 0
            ? "No scheduled tests are active right now. Please wait for admin schedule."
            : "Scheduled tests are available. Click Take Test.";
        return View("~/Views/Student/Portal/Index.cshtml");
    }
}

