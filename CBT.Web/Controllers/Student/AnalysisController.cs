using CBT.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Student;

[Authorize(Policy = "StudentOnly")]
[Route("student/analysis")]
public sealed class AnalysisController : Controller
{
    private readonly CbtDbContext _db;
    public AnalysisController(CbtDbContext db) { _db = db; }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);

        var subjectWise = await (from t in _db.Tests
                                 join tq in _db.TestQuestions on t.TestId equals tq.TestId
                                 join q in _db.Questions on tq.QuestionId equals q.QuestionId
                                 join c in _db.Chapters on q.ChapterId equals c.ChapterId
                                 join sct in _db.Sections on c.SectionId equals sct.SectionId
                                 join sy in _db.Syllabi on sct.SyllabusId equals sy.SyllabusId
                                 join sub in _db.Subjects on sy.SubjectId equals sub.SubjectId
                                 join a in _db.StudentAnswers on tq.TestQuestionId equals a.TestQuestionId into ag
                                 from a in ag.DefaultIfEmpty()
                                 where t.StudentId == studentId && t.Status == "Submitted"
                                 group new { q, a } by sub.SubjectName into g
                                 select new
                                 {
                                     Subject = g.Key,
                                     Attempted = g.Count(x => x.a != null && x.a.SelectedOption != null),
                                     Correct = g.Count(x => x.a != null && x.a.SelectedOption == x.q.CorrectAnswer),
                                 }).ToListAsync();

        var chapterWise = await (from t in _db.Tests
                                 join tq in _db.TestQuestions on t.TestId equals tq.TestId
                                 join q in _db.Questions on tq.QuestionId equals q.QuestionId
                                 join c in _db.Chapters on q.ChapterId equals c.ChapterId
                                 join a in _db.StudentAnswers on tq.TestQuestionId equals a.TestQuestionId into ag
                                 from a in ag.DefaultIfEmpty()
                                 where t.StudentId == studentId && t.Status == "Submitted"
                                 group new { q, a } by c.ChapterName into g
                                 select new
                                 {
                                     Chapter = g.Key,
                                     Attempted = g.Count(x => x.a != null && x.a.SelectedOption != null),
                                     Correct = g.Count(x => x.a != null && x.a.SelectedOption == x.q.CorrectAnswer),
                                 }).ToListAsync();

        var subjectMetrics = subjectWise
            .Select(x => new
            {
                Label = x.Subject,
                Attempted = x.Attempted,
                Correct = x.Correct,
                Accuracy = x.Attempted == 0 ? 0 : (x.Correct * 100.0 / x.Attempted)
            })
            .OrderByDescending(x => x.Accuracy)
            .ToList();

        var chapterMetrics = chapterWise
            .Select(x => new
            {
                Label = x.Chapter,
                Attempted = x.Attempted,
                Correct = x.Correct,
                Accuracy = x.Attempted == 0 ? 0 : (x.Correct * 100.0 / x.Attempted)
            })
            .OrderByDescending(x => x.Accuracy)
            .ToList();

        var overall = await (from t in _db.Tests
                             join r in _db.Results on t.TestId equals r.TestId
                             where t.StudentId == studentId
                             group r by 1 into g
                             select new
                             {
                                 Correct = g.Sum(x => x.CorrectCount),
                                 Wrong = g.Sum(x => x.WrongCount),
                                 Unattempted = g.Sum(x => x.UnattemptedCount)
                             }).FirstOrDefaultAsync();

        ViewBag.SubjectWise = subjectMetrics;
        ViewBag.ChapterWise = chapterMetrics;
        ViewBag.OverallCorrect = overall?.Correct ?? 0;
        ViewBag.OverallWrong = overall?.Wrong ?? 0;
        ViewBag.OverallUnattempted = overall?.Unattempted ?? 0;
        return View("~/Views/Student/Analysis/Index.cshtml");
    }
}

