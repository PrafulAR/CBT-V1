using CBT.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Student;

[Authorize(Policy = "StudentOnly")]
[Route("student/results")]
public sealed class ResultsController : Controller
{
    private readonly CbtDbContext _db;
    public ResultsController(CbtDbContext db) { _db = db; }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var rows = await (from t in _db.Tests
                          join r in _db.Results on t.TestId equals r.TestId
                          where t.StudentId == studentId
                          orderby t.TestId descending
                          select new { t.TestId, t.Mode, t.StartedAtUtc, r.Score, r.CorrectCount, r.WrongCount, r.UnattemptedCount, r.TimeTakenSeconds }).ToListAsync();
        return View("~/Views/Student/Results/Index.cshtml", rows);
    }

    [HttpGet("{testId:long}")]
    public async Task<IActionResult> Detail(long testId)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var row = await (from t in _db.Tests
                         join r in _db.Results on t.TestId equals r.TestId
                         where t.StudentId == studentId && t.TestId == testId
                         select new { t.TestId, t.Mode, t.StartedAtUtc, t.SubmittedAtUtc, t.TotalQuestions, r.Score, r.CorrectCount, r.WrongCount, r.UnattemptedCount, r.TimeTakenSeconds }).FirstOrDefaultAsync();
        if (row is null) return NotFound();
        return View("~/Views/Student/Results/Detail.cshtml", row);
    }
}

