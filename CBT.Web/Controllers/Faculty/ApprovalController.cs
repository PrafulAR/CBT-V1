using CBT.Web.Data;
using CBT.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Faculty;

[Authorize(Policy = "FacultyOnly")]
[Route("faculty")]
public sealed class ApprovalController : Controller
{
    private readonly CbtDbContext _db;
    public ApprovalController(CbtDbContext db) { _db = db; }

    [HttpGet("pending")]
    public async Task<IActionResult> Pending()
    {
        var rows = await _db.PendingQuestions
            .Where(x => x.Status == "Pending")
            .OrderByDescending(x => x.PendingQuestionId)
            .Take(200)
            .ToListAsync();

        ViewBag.BranchMap = await _db.Branches.ToDictionaryAsync(x => x.BranchId, x => x.BranchName);
        ViewBag.SubjectMap = await _db.Subjects.ToDictionaryAsync(x => x.SubjectId, x => x.SubjectName);
        ViewBag.SyllabusMap = await _db.Syllabi.ToDictionaryAsync(x => x.SyllabusId, x => x.SyllabusName);
        ViewBag.SectionMap = await _db.Sections.ToDictionaryAsync(x => x.SectionId, x => x.SectionName);
        ViewBag.ChapterNameMap = await _db.Chapters.ToDictionaryAsync(x => x.ChapterId, x => x.ChapterName);
        ViewBag.ChapterToSectionMap = await _db.Chapters.ToDictionaryAsync(x => x.ChapterId, x => x.SectionId);
        ViewBag.SectionToSyllabusMap = await _db.Sections.ToDictionaryAsync(x => x.SectionId, x => x.SyllabusId);
        ViewBag.SyllabusToSubjectMap = await _db.Syllabi.ToDictionaryAsync(x => x.SyllabusId, x => x.SubjectId);
        ViewBag.SubjectToBranchMap = await _db.Subjects.ToDictionaryAsync(x => x.SubjectId, x => x.BranchId);

        return View("~/Views/Faculty/Approval/Pending.cshtml", rows);
    }

    [HttpPost("approve/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(long id, string questionText, string optionA, string optionB, string optionC, string optionD, string correctAnswer, byte difficultyLevel)
    {
        var facultyId = int.Parse(User.FindFirst("sub")!.Value);
        var item = await _db.PendingQuestions.FirstOrDefaultAsync(x => x.PendingQuestionId == id && x.Status == "Pending");
        if (item is null) return RedirectToAction(nameof(Pending));

        item.QuestionText = questionText.Trim();
        item.OptionA = optionA.Trim();
        item.OptionB = optionB.Trim();
        item.OptionC = optionC.Trim();
        item.OptionD = optionD.Trim();
        item.CorrectAnswer = correctAnswer.Trim().ToUpperInvariant();
        item.DifficultyLevel = difficultyLevel is < 1 or > 5 ? (byte)1 : difficultyLevel;
        item.Status = "Approved";
        item.ReviewedByUserId = facultyId;
        item.ReviewedAtUtc = DateTime.UtcNow;

        _db.Questions.Add(new Question
        {
            ChapterId = item.ChapterId,
            DifficultyLevel = item.DifficultyLevel,
            QuestionText = item.QuestionText,
            OptionA = item.OptionA,
            OptionB = item.OptionB,
            OptionC = item.OptionC,
            OptionD = item.OptionD,
            CorrectAnswer = item.CorrectAnswer,
            Status = "Approved",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Pending));
    }

    [HttpPost("reject/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(long id, string? feedback)
    {
        var facultyId = int.Parse(User.FindFirst("sub")!.Value);
        var item = await _db.PendingQuestions.FirstOrDefaultAsync(x => x.PendingQuestionId == id && x.Status == "Pending");
        if (item is null) return RedirectToAction(nameof(Pending));
        item.Status = "Rejected";
        item.FacultyFeedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        item.ReviewedByUserId = facultyId;
        item.ReviewedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Pending));
    }
}

