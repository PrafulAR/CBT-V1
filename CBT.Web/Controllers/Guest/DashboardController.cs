using CBT.Web.Data;
using CBT.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Controllers.Guest;

[Authorize(Policy = "GuestOnly")]
[Route("guest")]
public sealed class DashboardController : Controller
{
    private readonly CbtDbContext _db;
    public DashboardController(CbtDbContext db) { _db = db; }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Index()
    {
        var userId = int.Parse(User.FindFirst("sub")!.Value);
        ViewBag.Branches = await _db.Branches.Where(x => x.IsActive).OrderBy(x => x.BranchName).ToListAsync();
        ViewBag.Subjects = await _db.Subjects.OrderBy(x => x.SubjectName).ToListAsync();
        ViewBag.Syllabi = await _db.Syllabi.OrderBy(x => x.SyllabusName).ToListAsync();
        ViewBag.Sections = await _db.Sections.OrderBy(x => x.SectionName).ToListAsync();
        ViewBag.Chapters = await _db.Chapters.OrderBy(x => x.ChapterName).ToListAsync();
        var submissions = await _db.PendingQuestions
            .Where(x => x.CreatedByUserId == userId)
            .OrderByDescending(x => x.PendingQuestionId)
            .Take(100)
            .ToListAsync();
        return View("~/Views/Guest/Dashboard/Index.cshtml", submissions);
    }

    [HttpPost("upload-question")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadQuestion(int branchId, int subjectId, int syllabusId, int sectionId, int chapterId, byte difficultyLevel, string questionText, string optionA, string optionB, string optionC, string optionD, string correctAnswer)
    {
        var userId = int.Parse(User.FindFirst("sub")!.Value);
        var answer = (correctAnswer ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(questionText) ||
            string.IsNullOrWhiteSpace(optionA) ||
            string.IsNullOrWhiteSpace(optionB) ||
            string.IsNullOrWhiteSpace(optionC) ||
            string.IsNullOrWhiteSpace(optionD) ||
            !new[] { "A", "B", "C", "D" }.Contains(answer))
        {
            TempData["GuestError"] = "Please fill all fields and set Correct Answer as A/B/C/D.";
            return Redirect("/guest/dashboard");
        }

        var hierarchyValid = await (from ch in _db.Chapters
                                    join sec in _db.Sections on ch.SectionId equals sec.SectionId
                                    join syl in _db.Syllabi on sec.SyllabusId equals syl.SyllabusId
                                    join sub in _db.Subjects on syl.SubjectId equals sub.SubjectId
                                    where ch.ChapterId == chapterId
                                          && sec.SectionId == sectionId
                                          && syl.SyllabusId == syllabusId
                                          && sub.SubjectId == subjectId
                                          && sub.BranchId == branchId
                                          && ch.IsActive && sec.IsActive && syl.IsActive && sub.IsActive
                                    select ch.ChapterId).AnyAsync();
        if (!hierarchyValid)
        {
            TempData["GuestError"] = "Selected hierarchy is invalid. Please select Branch -> Subject -> Syllabus -> Section -> Chapter correctly.";
            return Redirect("/guest/dashboard");
        }

        _db.PendingQuestions.Add(new PendingQuestion
        {
            SubjectId = subjectId,
            ChapterId = chapterId,
            DifficultyLevel = difficultyLevel is < 1 or > 5 ? (byte)1 : difficultyLevel,
            QuestionText = NormalizeQuestionText(questionText),
            OptionA = NormalizeQuestionText(optionA),
            OptionB = NormalizeQuestionText(optionB),
            OptionC = NormalizeQuestionText(optionC),
            OptionD = NormalizeQuestionText(optionD),
            CorrectAnswer = answer,
            CreatedByUserId = userId,
            Status = "Pending",
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["GuestOk"] = "Question submitted for faculty approval. You can add another question now.";
        return Redirect("/guest/dashboard");
    }

    [HttpGet("upload-template")]
    public IActionResult DownloadUploadTemplate()
    {
        const string csv = "DifficultyLevel,QuestionText,OptionA,OptionB,OptionC,OptionD,CorrectAnswer\n";
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "guest-question-upload-template.csv");
    }

    [HttpPost("upload-bulk")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadBulkQuestions(int branchId, int subjectId, int syllabusId, int sectionId, int chapterId, IFormFile uploadFile)
    {
        if (uploadFile is null || uploadFile.Length == 0)
        {
            TempData["GuestError"] = "Please choose a CSV file.";
            return Redirect("/guest/dashboard");
        }

        var userId = int.Parse(User.FindFirst("sub")!.Value);
        var hierarchyValid = await (from ch in _db.Chapters
                                    join sec in _db.Sections on ch.SectionId equals sec.SectionId
                                    join syl in _db.Syllabi on sec.SyllabusId equals syl.SyllabusId
                                    join sub in _db.Subjects on syl.SubjectId equals sub.SubjectId
                                    where ch.ChapterId == chapterId
                                          && sec.SectionId == sectionId
                                          && syl.SyllabusId == syllabusId
                                          && sub.SubjectId == subjectId
                                          && sub.BranchId == branchId
                                          && ch.IsActive && sec.IsActive && syl.IsActive && sub.IsActive
                                    select ch.ChapterId).AnyAsync();
        if (!hierarchyValid)
        {
            TempData["GuestError"] = "Selected hierarchy is invalid. Please select Branch -> Subject -> Syllabus -> Section -> Chapter correctly.";
            return Redirect("/guest/dashboard");
        }

        var backupFileName = await SaveUploadBackupAsync(uploadFile, $"guest_{userId}");
        using var reader = new StreamReader(uploadFile.OpenReadStream(), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var header = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(header))
        {
            TempData["GuestError"] = "Uploaded file is empty.";
            return Redirect("/guest/dashboard");
        }

        var delimiter = DetectDelimiter(header);
        if (!HasExpectedBulkHeader(header, delimiter))
        {
            TempData["GuestError"] = "Invalid template format. Use the downloaded template: DifficultyLevel,QuestionText,OptionA,OptionB,OptionC,OptionD,CorrectAnswer";
            return Redirect("/guest/dashboard");
        }
        string? line;
        var totalRows = 0;
        var imported = 0;
        var skipped = 0;
        while ((line = await reader.ReadLineAsync()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line)) { continue; }
            totalRows++;
            var parts = ParseCsvLine(line, delimiter);
            if (parts.Count != 7) { skipped++; continue; }

            var diff = byte.TryParse(parts[0], out var diffRaw) ? diffRaw : (byte)1;
            var qText = NormalizeQuestionText(Clamp(parts[1], 4000));
            var a = NormalizeQuestionText(Clamp(parts[2], 1000));
            var b = NormalizeQuestionText(Clamp(parts[3], 1000));
            var c = NormalizeQuestionText(Clamp(parts[4], 1000));
            var d = NormalizeQuestionText(Clamp(parts[5], 1000));
            var answer = NormalizeAnswer(parts[6]);

            if (string.IsNullOrWhiteSpace(qText))
            {
                skipped++;
                continue;
            }

            if (!IsValidQuestion(qText, a, b, c, d, answer, diff))
            {
                skipped++;
                continue;
            }

            _db.PendingQuestions.Add(new PendingQuestion
            {
                SubjectId = subjectId,
                ChapterId = chapterId,
                DifficultyLevel = diff is < 1 or > 5 ? (byte)1 : diff,
                QuestionText = qText,
                OptionA = a,
                OptionB = b,
                OptionC = c,
                OptionD = d,
                CorrectAnswer = answer,
                CreatedByUserId = userId,
                Status = "Pending",
                CreatedAtUtc = DateTime.UtcNow
            });
            imported++;
        }

        await _db.SaveChangesAsync();
        TempData["GuestOk"] = $"Bulk upload processed. Data rows read: {totalRows}, imported: {imported}, skipped: {skipped}. Backup created: {backupFileName}.";
        return Redirect("/guest/dashboard");
    }

    private static bool IsValidQuestion(string q, string a, string b, string c, string d, string ans, byte difficulty)
    {
        if (string.IsNullOrWhiteSpace(q) || string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || string.IsNullOrWhiteSpace(c) || string.IsNullOrWhiteSpace(d))
        {
            return false;
        }
        if (difficulty is < 1 or > 5) return false;
        return new[] { "A", "B", "C", "D" }.Contains(ans);
    }

    private static List<string> ParseCsvLine(string line, char delimiter)
    {
        var normalizedLine = (line ?? "").Trim();
        if (normalizedLine.Length >= 2 && normalizedLine.StartsWith('"') && normalizedLine.EndsWith('"'))
        {
            normalizedLine = normalizedLine[1..^1];
        }

        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < normalizedLine.Length; i++)
        {
            var ch = normalizedLine[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < normalizedLine.Length && normalizedLine[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == delimiter && !inQuotes)
            {
                result.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        result.Add(current.ToString().Trim());
        return result;
    }

    private static char DetectDelimiter(string header)
    {
        if (header.Contains(';')) return ';';
        if (header.Contains('\t')) return '\t';
        return ',';
    }

    private static bool HasExpectedBulkHeader(string header, char delimiter)
    {
        var parts = ParseCsvLine(header, delimiter).Select(x => x.Trim()).ToList();
        var expected = new[] { "DifficultyLevel", "QuestionText", "OptionA", "OptionB", "OptionC", "OptionD", "CorrectAnswer" };
        if (parts.Count != expected.Length) return false;
        for (var i = 0; i < expected.Length; i++)
        {
            if (!string.Equals(parts[i], expected[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    private static string NormalizeAnswer(string raw)
    {
        var value = (raw ?? "").Trim().Trim('"').ToUpperInvariant();
        return value switch
        {
            "A" => "A",
            "B" => "B",
            "C" => "C",
            "D" => "D",
            _ when value.StartsWith("A") => "A",
            _ when value.StartsWith("B") => "B",
            _ when value.StartsWith("C") => "C",
            _ when value.StartsWith("D") => "D",
            _ => value.Length > 0 ? value[..1] : ""
        };
    }

    private static string Clamp(string? text, int maxLen)
    {
        var value = (text ?? "").Trim().Trim('"');
        return value.Length <= maxLen ? value : value[..maxLen];
    }

    private static string NormalizeQuestionText(string? text)
    {
        // Keep plain dots instead of single-character ellipsis to avoid display issues from varied CSV editors.
        return (text ?? "").Trim().Replace("…", "...", StringComparison.Ordinal);
    }

    private static async Task<string> SaveUploadBackupAsync(IFormFile uploadFile, string actorPrefix)
    {
        var backupRoot = Path.Combine(Directory.GetCurrentDirectory(), "backups", "question-uploads");
        Directory.CreateDirectory(backupRoot);

        var safeOriginalName = Path.GetFileName(uploadFile.FileName);
        var backupFileName = $"{actorPrefix}_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}_{safeOriginalName}";
        var fullPath = Path.Combine(backupRoot, backupFileName);

        await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await uploadFile.CopyToAsync(fs);
        return backupFileName;
    }
}

