using CBT.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CBT.Web.Controllers.Faculty;

[Authorize(Policy = "FacultyOnly")]
[Route("faculty")]
public sealed class PortalController : Controller
{
    private readonly CbtDbContext _db;
    public PortalController(CbtDbContext db) { _db = db; }

    [HttpGet("dashboard")]
    public IActionResult Dashboard() => View("~/Views/Faculty/Portal/Dashboard.cshtml");

    [HttpGet("students")]
    public async Task<IActionResult> Students()
    {
        var students = await _db.Students
            .OrderByDescending(x => x.StudentId)
            .Take(500)
            .ToListAsync();
        var branchMap = await _db.Branches.ToDictionaryAsync(x => x.BranchId, x => x.BranchName);
        ViewBag.BranchMap = branchMap;
        return View("~/Views/Faculty/Portal/Students.cshtml", students);
    }

    [HttpGet("student-access")]
    public async Task<IActionResult> StudentAccess()
    {
        var students = await _db.Students
            .OrderByDescending(x => x.StudentId)
            .Take(500)
            .ToListAsync();
        var branchMap = await _db.Branches.ToDictionaryAsync(x => x.BranchId, x => x.BranchName);
        ViewBag.BranchMap = branchMap;
        return View("~/Views/Faculty/Portal/StudentAccess.cshtml", students);
    }

    [HttpPost("students/{studentId:int}/toggle-access")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStudentAccess(int studentId)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.StudentId == studentId);
        if (student is not null)
        {
            student.IsActive = !student.IsActive;
            await _db.SaveChangesAsync();
            TempData["FacultyOk"] = student.IsActive ? "Student access restored." : "Student access revoked.";
        }
        return Redirect("/faculty/student-access");
    }

    [HttpGet("students/{studentId:int}/performance")]
    public async Task<IActionResult> StudentPerformance(int studentId)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.StudentId == studentId);
        if (student is null) return NotFound();

        var results = await (from t in _db.Tests
                             join st in _db.ScheduledTests on t.ScheduledTestId equals st.ScheduledTestId
                             join r in _db.Results on t.TestId equals r.TestId
                             where t.StudentId == studentId && t.ScheduledTestId != null
                             orderby t.TestId descending
                             select new
                             {
                                 t.TestId,
                                 st.Title,
                                 t.Mode,
                                 t.StartedAtUtc,
                                 t.TotalQuestions,
                                 r.Score,
                                 r.CorrectCount,
                                 r.WrongCount,
                                 r.UnattemptedCount,
                                 r.TimeTakenSeconds,
                                 ResultStatus = t.TotalQuestions > 0 && (r.Score * 100.0 / t.TotalQuestions) >= 36.0 ? "Pass" : "Fail"
                             }).ToListAsync();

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
                                     Label = g.Key,
                                     Attempted = g.Count(x => x.a != null && x.a.SelectedOption != null),
                                     Correct = g.Count(x => x.a != null && x.a.SelectedOption == x.q.CorrectAnswer)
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
                                     Label = g.Key,
                                     Attempted = g.Count(x => x.a != null && x.a.SelectedOption != null),
                                     Correct = g.Count(x => x.a != null && x.a.SelectedOption == x.q.CorrectAnswer)
                                 }).ToListAsync();

        ViewBag.Student = student;
        ViewBag.Results = results;
        ViewBag.SubjectWise = subjectWise.Select(x => new { x.Label, x.Attempted, x.Correct, Accuracy = x.Attempted == 0 ? 0 : x.Correct * 100.0 / x.Attempted }).ToList();
        ViewBag.ChapterWise = chapterWise.Select(x => new { x.Label, x.Attempted, x.Correct, Accuracy = x.Attempted == 0 ? 0 : x.Correct * 100.0 / x.Attempted }).ToList();
        ViewBag.StudentCorrect = results.Sum(x => (int)x.CorrectCount);
        ViewBag.StudentWrong = results.Sum(x => (int)x.WrongCount);
        ViewBag.StudentUnattempted = results.Sum(x => (int)x.UnattemptedCount);

        return View("~/Views/Faculty/Portal/StudentPerformance.cshtml");
    }

    [HttpGet("students/{studentId:int}/tests/{testId:long}/pdf")]
    public async Task<IActionResult> DownloadStudentTestPdf(int studentId, long testId)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.StudentId == studentId);
        if (student is null) return NotFound();

        var test = await _db.Tests.FirstOrDefaultAsync(x => x.TestId == testId && x.StudentId == studentId);
        if (test is null || test.ScheduledTestId is null) return NotFound();

        var schedule = await _db.ScheduledTests.FirstOrDefaultAsync(x => x.ScheduledTestId == test.ScheduledTestId.Value);
        var result = await _db.Results.FirstOrDefaultAsync(x => x.TestId == testId);

        var questionRows = await (from tq in _db.TestQuestions
                                  join q in _db.Questions on tq.QuestionId equals q.QuestionId
                                  join a in _db.StudentAnswers on tq.TestQuestionId equals a.TestQuestionId into ag
                                  from a in ag.DefaultIfEmpty()
                                  where tq.TestId == testId
                                  orderby tq.SequenceNo
                                  select new
                                  {
                                      tq.SequenceNo,
                                      tq.TestQuestionId,
                                      q.QuestionText,
                                      q.OptionA,
                                      q.OptionB,
                                      q.OptionC,
                                      q.OptionD,
                                      q.CorrectAnswer,
                                      Visited = (bool?)a.Visited,
                                      MarkedForReview = (bool?)a.MarkedForReview,
                                      SelectedOption = a.SelectedOption
                                  }).ToListAsync();

        string GetActionLabel(bool? visited, bool? markedForReview, string? selectedOption)
        {
            if (visited != true) return "Not visited";
            if (markedForReview == true && string.IsNullOrWhiteSpace(selectedOption)) return "Marked for review (no answer)";
            if (markedForReview == true) return "Marked for review";
            if (string.IsNullOrWhiteSpace(selectedOption)) return "Visited (skipped)";
            return "Answered";
        }

        var branchName = student.BranchId.HasValue
            ? await _db.Branches.Where(b => b.BranchId == student.BranchId.Value).Select(b => b.BranchName).FirstOrDefaultAsync() ?? "-"
            : "-";

        var totalQuestions = test.TotalQuestions;
        var score = result?.Score ?? 0;
        var percentage = totalQuestions <= 0 ? 0 : (score * 100.0 / totalQuestions);
        var passFail = percentage >= 36.0 ? "Pass" : "Fail";

        var generatedAt = DateTime.Now;
        var title = schedule?.Title ?? $"Scheduled Test #{test.ScheduledTestId}";

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text("CBT System - Student Test Report").FontSize(16).SemiBold();
                    col.Item().Text(title).FontSize(12).SemiBold().FontColor(Colors.Blue.Medium);
                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(10).Column(b =>
                    {
                        b.Spacing(4);
                        b.Item().Text(text =>
                        {
                            text.Span("Student: ").SemiBold();
                            text.Span(student.FullName);
                            text.Span("  |  ");
                            text.Span("Username: ").SemiBold();
                            text.Span(student.Username);
                        });
                        b.Item().Text(text =>
                        {
                            text.Span("Registration No: ").SemiBold();
                            text.Span(string.IsNullOrWhiteSpace(student.RegistrationNo) ? "-" : student.RegistrationNo);
                            text.Span("  |  ");
                            text.Span("Branch: ").SemiBold();
                            text.Span(branchName);
                        });
                        b.Item().Text(text =>
                        {
                            text.Span("Test Id: ").SemiBold();
                            text.Span(test.TestId.ToString());
                            text.Span("  |  ");
                            text.Span("Mode: ").SemiBold();
                            text.Span(test.Mode);
                            text.Span("  |  ");
                            text.Span("Status: ").SemiBold();
                            text.Span(test.Status);
                        });
                        b.Item().Text(text =>
                        {
                            text.Span("Started: ").SemiBold();
                            text.Span(test.StartedAtUtc.ToLocalTime().ToString("dd MMM yyyy hh:mm tt"));
                            text.Span("  |  ");
                            text.Span("Submitted: ").SemiBold();
                            text.Span(test.SubmittedAtUtc.HasValue ? test.SubmittedAtUtc.Value.ToLocalTime().ToString("dd MMM yyyy hh:mm tt") : "-");
                        });
                        b.Item().Text(text =>
                        {
                            text.Span("Score: ").SemiBold();
                            text.Span($"{score} / {totalQuestions} ({Math.Round(percentage, 2)}%)");
                            text.Span("  |  ");
                            text.Span("Result: ").SemiBold();
                            text.Span(passFail).FontColor(passFail == "Pass" ? Colors.Green.Darken2 : Colors.Red.Darken2).SemiBold();
                        });
                        b.Item().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontColor(Colors.Grey.Darken1));
                            text.Span("Generated: ").SemiBold();
                            text.Span(generatedAt.ToString("dd MMM yyyy hh:mm tt"));
                        });
                    });

                    col.Item().Text("Question Review").FontSize(12).SemiBold();

                    if (questionRows.Count == 0)
                    {
                        col.Item().Text("No questions found for this test.").FontColor(Colors.Red.Darken2);
                    }
                    else
                    {
                        foreach (var row in questionRows)
                        {
                            col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(qc =>
                            {
                                qc.Spacing(6);

                                qc.Item().Text(text =>
                                {
                                    text.Span($"Q{row.SequenceNo}. ").SemiBold();
                                    text.Span(row.QuestionText ?? string.Empty);
                                });

                                string selected = string.IsNullOrWhiteSpace(row.SelectedOption) ? "-" : row.SelectedOption!;
                                string actionLabel = GetActionLabel(row.Visited, row.MarkedForReview, row.SelectedOption);

                                qc.Item().Text(text =>
                                {
                                    text.DefaultTextStyle(x => x.FontColor(Colors.Grey.Darken2));
                                    text.Span("Correct: ").SemiBold();
                                    text.Span(row.CorrectAnswer);
                                    text.Span("  |  ");
                                    text.Span("Student: ").SemiBold();
                                    text.Span(selected);
                                    text.Span("  |  ");
                                    text.Span("Action: ").SemiBold();
                                    text.Span(actionLabel);
                                });

                                qc.Item().Table(t =>
                                {
                                    t.ColumnsDefinition(cols =>
                                    {
                                        cols.RelativeColumn(1);
                                        cols.RelativeColumn(6);
                                    });

                                    void OptionRow(string key, string? value)
                                    {
                                        var isCorrect = string.Equals(row.CorrectAnswer, key, StringComparison.OrdinalIgnoreCase);
                                        var isSelected = string.Equals(row.SelectedOption, key, StringComparison.OrdinalIgnoreCase);

                                        t.Cell().Element(e => e.PaddingVertical(2)).Text(key + ")");
                                        t.Cell().Element(e => e.PaddingVertical(2)).Text(txt =>
                                        {
                                            txt.Span(value ?? string.Empty);
                                            if (isCorrect)
                                                txt.Span("  (Correct)").SemiBold().FontColor(Colors.Green.Darken2);
                                            if (isSelected)
                                                txt.Span("  (Selected)").SemiBold().FontColor(Colors.Blue.Darken2);
                                        });
                                    }

                                    OptionRow("A", row.OptionA);
                                    OptionRow("B", row.OptionB);
                                    OptionRow("C", row.OptionC);
                                    OptionRow("D", row.OptionD);
                                });
                            });
                        }
                    }
                });

                page.Footer()
                    .AlignRight()
                    .Text(x =>
                    {
                        x.DefaultTextStyle(s => s.FontSize(9).FontColor(Colors.Grey.Darken1));
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
            });
        });

        var pdfBytes = doc.GeneratePdf();
        var safeName = $"{student.FullName}".Replace(" ", "_");
        var fileName = $"CBT_Report_{safeName}_Test{test.TestId}.pdf";
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("overall-performance")]
    public async Task<IActionResult> OverallPerformance()
    {
        var overall = await (from r in _db.Results
                             group r by 1 into g
                             select new
                             {
                                 TotalTests = g.Count(),
                                 AvgScore = g.Average(x => (double)x.Score),
                                 AvgCorrect = g.Average(x => (double)x.CorrectCount),
                                 AvgWrong = g.Average(x => (double)x.WrongCount),
                                 AvgUnattempted = g.Average(x => (double)x.UnattemptedCount)
                             }).FirstOrDefaultAsync();

        var schedulePerformance = await (from st in _db.ScheduledTests
                                         join t in _db.Tests on st.ScheduledTestId equals t.ScheduledTestId into tg
                                         from t in tg.DefaultIfEmpty()
                                         join r in _db.Results on t.TestId equals r.TestId into rg
                                         from r in rg.DefaultIfEmpty()
                                         group new { t, r } by new { st.ScheduledTestId, st.Title } into g
                                         orderby g.Key.ScheduledTestId descending
                                         select new
                                         {
                                             g.Key.ScheduledTestId,
                                             g.Key.Title,
                                             Attempts = g.Count(x => x.t != null),
                                             AvgScore = g.Where(x => x.r != null).Select(x => (double?)x.r!.Score).Average() ?? 0,
                                             AvgCorrect = g.Where(x => x.r != null).Select(x => (double?)x.r!.CorrectCount).Average() ?? 0
                                         }).Take(200).ToListAsync();

        var studentAttemptStatus = await (from st in _db.ScheduledTests
                                          join t in _db.Tests on st.ScheduledTestId equals t.ScheduledTestId
                                          join s in _db.Students on t.StudentId equals s.StudentId
                                          join r in _db.Results on t.TestId equals r.TestId into rg
                                          from r in rg.DefaultIfEmpty()
                                          orderby st.ScheduledTestId descending, t.TestId descending
                                          select new
                                          {
                                              st.ScheduledTestId,
                                              ScheduleTitle = st.Title,
                                              t.TestId,
                                              s.StudentId,
                                              s.FullName,
                                              s.Username,
                                              t.TotalQuestions,
                                              Score = r != null ? r.Score : 0,
                                              StartedAtUtc = t.StartedAtUtc,
                                              ResultStatus = r == null
                                                  ? "Pending"
                                                  : (t.TotalQuestions > 0 && (r.Score * 100.0 / t.TotalQuestions) >= 36.0 ? "Pass" : "Fail")
                                          }).Take(1000).ToListAsync();

        ViewBag.Overall = overall;
        ViewBag.SchedulePerformance = schedulePerformance;
        ViewBag.StudentAttemptStatus = studentAttemptStatus;
        ViewBag.PassCount = studentAttemptStatus.Count(x => x.ResultStatus == "Pass");
        ViewBag.FailCount = studentAttemptStatus.Count(x => x.ResultStatus == "Fail");
        ViewBag.PendingCount = studentAttemptStatus.Count(x => x.ResultStatus == "Pending");
        return View("~/Views/Faculty/Portal/OverallPerformance.cshtml");
    }
}
