using CBT.Web.Data;
using CBT.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Student;

[Authorize(Policy = "StudentOnly")]
[Route("student/exam")]
public sealed class ExamController : Controller
{
    private readonly CbtDbContext _db;
    public ExamController(CbtDbContext db) { _db = db; }

    [HttpGet("setup")]
    public IActionResult Setup()
    {
        TempData["ExamError"] = "You can take tests only when an admin schedules them.";
        return Redirect("/student/portal");
    }

    [HttpPost("start-scheduled/{scheduleId:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartScheduled(long scheduleId)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var now = DateTime.UtcNow;
        var schedule = await _db.ScheduledTests.FirstOrDefaultAsync(s => s.ScheduledTestId == scheduleId && s.IsActive && s.StartAtUtc <= now && s.EndAtUtc >= now);
        if (schedule is null)
        {
            TempData["ExamError"] = "Selected schedule is not active.";
            return Redirect("/student/portal");
        }

        var alreadyTaken = await _db.Tests.AnyAsync(t => t.StudentId == studentId && t.ScheduledTestId == scheduleId);
        if (alreadyTaken)
        {
            TempData["ExamError"] = "You have already taken this scheduled test.";
            return Redirect("/student/portal");
        }

        return await Start(schedule.BranchId, schedule.SubjectId, schedule.SyllabusId, schedule.SectionId, schedule.ChapterId, schedule.DurationMinutes, schedule.TotalQuestions, "Exam", schedule.ScheduledTestId);
    }

    [HttpPost("start")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int? branchId, int? subjectId, int? syllabusId, int? sectionId, int? chapterId, int durationMinutes, int totalQuestions, string mode = "Exam", long? scheduledTestId = null)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        durationMinutes = durationMinutes is 5 or 15 or 30 or 60 ? durationMinutes : 15;
        totalQuestions = Math.Clamp(totalQuestions, 5, 200);

        var query = from q in _db.Questions
                    join c in _db.Chapters on q.ChapterId equals c.ChapterId
                    join s in _db.Sections on c.SectionId equals s.SectionId
                    join sy in _db.Syllabi on s.SyllabusId equals sy.SyllabusId
                    join sub in _db.Subjects on sy.SubjectId equals sub.SubjectId
                    where q.IsActive && q.Status == "Approved"
                    select new { q.QuestionId, q.ChapterId, c.SectionId, sy.SyllabusId, sy.SubjectId, sub.BranchId };
        if (branchId.HasValue)
        {
            query = query.Where(x => x.BranchId == branchId.Value);
        }
        if (subjectId.HasValue)
        {
            query = query.Where(x => x.SubjectId == subjectId.Value);
        }
        if (syllabusId.HasValue)
        {
            query = query.Where(x => x.SyllabusId == syllabusId.Value);
        }
        if (sectionId.HasValue)
        {
            query = query.Where(x => x.SectionId == sectionId.Value);
        }
        if (chapterId.HasValue)
        {
            query = query.Where(x => x.ChapterId == chapterId.Value);
        }

        List<long> selectedIds;
        if (scheduledTestId.HasValue)
        {
            selectedIds = await _db.ScheduledTestQuestions
                .Where(x => x.ScheduledTestId == scheduledTestId.Value)
                .Select(x => x.QuestionId)
                .ToListAsync();

            if (selectedIds.Count == 0)
            {
                var candidatePaperIds = await query
                    .Select(x => x.QuestionId)
                    .ToListAsync();

                var paperIds = candidatePaperIds
                    .OrderBy(_ => Guid.NewGuid())
                    .Take(totalQuestions)
                    .ToList();

                if (paperIds.Count > 0)
                {
                    _db.ScheduledTestQuestions.AddRange(paperIds.Select(id => new ScheduledTestQuestion
                    {
                        ScheduledTestId = scheduledTestId.Value,
                        QuestionId = id
                    }));
                    try
                    {
                        await _db.SaveChangesAsync();
                    }
                    catch
                    {
                        // Another student may have initialized the same paper concurrently.
                    }
                }

                selectedIds = await _db.ScheduledTestQuestions
                    .Where(x => x.ScheduledTestId == scheduledTestId.Value)
                    .Select(x => x.QuestionId)
                    .ToListAsync();
            }

            // Same paper for all students, but shuffled order per student.
            selectedIds = selectedIds.OrderBy(_ => Guid.NewGuid()).ToList();
        }
        else
        {
            var candidateIds = await query
                .Select(x => x.QuestionId)
                .ToListAsync();

            selectedIds = candidateIds
                .OrderBy(_ => Guid.NewGuid())
                .Take(totalQuestions)
                .ToList();
        }

        if (selectedIds.Count == 0)
        {
            TempData["ExamError"] = "No approved questions available for selected filter.";
            return RedirectToAction(nameof(Setup));
        }

        var test = new Test
        {
            ScheduledTestId = scheduledTestId,
            StudentId = studentId,
            Mode = mode == "Learning" ? "Learning" : "Exam",
            SubjectId = subjectId,
            StartedAtUtc = DateTime.UtcNow,
            DurationSeconds = durationMinutes * 60,
            TotalQuestions = selectedIds.Count,
            Status = "InProgress",
            ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString()
        };
        _db.Tests.Add(test);
        await _db.SaveChangesAsync();

        var seq = 1;
        foreach (var qid in selectedIds)
        {
            _db.TestQuestions.Add(new TestQuestion { TestId = test.TestId, QuestionId = qid, SequenceNo = seq++ });
        }
        await _db.SaveChangesAsync();
        return Redirect($"/student/exam/{test.TestId}");
    }

    [HttpGet("{testId:long}")]
    public async Task<IActionResult> Run(long testId)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var test = await _db.Tests.FirstOrDefaultAsync(x => x.TestId == testId && x.StudentId == studentId);
        if (test is null) { return NotFound(); }
        return View("~/Views/Student/Exam/Run.cshtml", test);
    }

    [HttpGet("{testId:long}/state")]
    public async Task<IActionResult> State(long testId)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var test = await _db.Tests.FirstOrDefaultAsync(x => x.TestId == testId && x.StudentId == studentId);
        if (test is null) return NotFound();

        var qRows = await (from tq in _db.TestQuestions
                           join q in _db.Questions on tq.QuestionId equals q.QuestionId
                           join a in _db.StudentAnswers on tq.TestQuestionId equals a.TestQuestionId into aGroup
                           from a in aGroup.DefaultIfEmpty()
                           where tq.TestId == testId
                           orderby tq.SequenceNo
                           select new
                           {
                               tq.TestQuestionId,
                               tq.SequenceNo,
                               q.QuestionText,
                               q.OptionA,
                               q.OptionB,
                               q.OptionC,
                               q.OptionD,
                               SelectedOption = a != null ? a.SelectedOption : null,
                               MarkedForReview = a != null && a.MarkedForReview
                           }).ToListAsync();

        var elapsed = (int)(DateTime.UtcNow - test.StartedAtUtc).TotalSeconds;
        var remaining = Math.Max(0, test.DurationSeconds - elapsed);
        return Json(new
        {
            testId = test.TestId,
            status = test.Status,
            remainingSeconds = remaining,
            questions = qRows
        });
    }

    public sealed record SaveAnswerRequest(long TestQuestionId, string? SelectedOption, bool MarkedForReview);

    [HttpPost("{testId:long}/answer")]
    public async Task<IActionResult> SaveAnswer(long testId, [FromBody] SaveAnswerRequest req)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var test = await _db.Tests.FirstOrDefaultAsync(x => x.TestId == testId && x.StudentId == studentId);
        if (test is null || test.Status != "InProgress") return BadRequest();

        var elapsed = (int)(DateTime.UtcNow - test.StartedAtUtc).TotalSeconds;
        if (elapsed >= test.DurationSeconds) { return BadRequest("Time expired."); }

        var tq = await _db.TestQuestions.FirstOrDefaultAsync(x => x.TestQuestionId == req.TestQuestionId && x.TestId == testId);
        if (tq is null) return BadRequest();

        var ans = await _db.StudentAnswers.FirstOrDefaultAsync(x => x.TestQuestionId == req.TestQuestionId);
        var option = string.IsNullOrWhiteSpace(req.SelectedOption) ? null : req.SelectedOption.Trim().ToUpperInvariant();
        if (ans is null)
        {
            ans = new StudentAnswer
            {
                TestQuestionId = req.TestQuestionId,
                Visited = true,
                MarkedForReview = req.MarkedForReview,
                SelectedOption = option,
                AnsweredAtUtc = option is null ? null : DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };
            _db.StudentAnswers.Add(ans);
        }
        else
        {
            ans.Visited = true;
            ans.MarkedForReview = req.MarkedForReview;
            ans.SelectedOption = option;
            ans.AnsweredAtUtc = option is null ? null : DateTime.UtcNow;
            ans.UpdatedAtUtc = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return Ok(new { ok = true });
    }

    [HttpPost("{testId:long}/submit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(long testId)
    {
        var studentId = int.Parse(User.FindFirst("sub")!.Value);
        var test = await _db.Tests.FirstOrDefaultAsync(x => x.TestId == testId && x.StudentId == studentId);
        if (test is null) return NotFound();
        if (test.Status != "Submitted")
        {
            test.Status = "Submitted";
            test.SubmittedAtUtc = DateTime.UtcNow;

            var rows = await (from tq in _db.TestQuestions
                              join q in _db.Questions on tq.QuestionId equals q.QuestionId
                              join a in _db.StudentAnswers on tq.TestQuestionId equals a.TestQuestionId into g
                              from a in g.DefaultIfEmpty()
                              where tq.TestId == testId
                              select new { q.CorrectAnswer, Selected = a != null ? a.SelectedOption : null }).ToListAsync();

            var correct = rows.Count(x => x.Selected != null && x.Selected == x.CorrectAnswer);
            var wrong = rows.Count(x => x.Selected != null && x.Selected != x.CorrectAnswer);
            var unattempted = rows.Count(x => x.Selected == null);
            var timeTaken = (int)((test.SubmittedAtUtc!.Value - test.StartedAtUtc).TotalSeconds);
            timeTaken = Math.Clamp(timeTaken, 0, test.DurationSeconds);

            _db.Results.Add(new Result
            {
                TestId = testId,
                CorrectCount = correct,
                WrongCount = wrong,
                UnattemptedCount = unattempted,
                Score = correct,
                TimeTakenSeconds = timeTaken,
                ComputedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        return Redirect($"/student/results/{testId}");
    }
}

