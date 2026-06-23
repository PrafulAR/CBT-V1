using CBT.Web.Data;
using CBT.Web.Data.Entities;
using CBT.Web.Services;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;

namespace CBT.Web.Controllers.Admin;

[Authorize(Policy = "AdminOnly")]
[Route("admin/manage")]
public sealed class ManagementController : Controller
{
    private readonly CbtDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly PasswordService _passwords;

    public ManagementController(CbtDbContext db, IWebHostEnvironment env, PasswordService passwords)
    {
        _db = db;
        _env = env;
        _passwords = passwords;
    }

    [HttpGet("")]
    public IActionResult Index() => View("~/Views/Admin/Management/Index.cshtml");

    [HttpGet("settings")]
    public IActionResult Settings() => View("~/Views/Admin/Management/Settings.cshtml");

    [HttpPost("settings/files-backup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FilesBackup()
    {
        // We want the whole CBT folder, not only CBT.Web.
        var contentRoot = _env.ContentRootPath; // e.g. D:\CBT 1.0\CBT.Web
        var cbtRoot = Directory.GetParent(contentRoot)?.FullName ?? contentRoot; // e.g. D:\CBT 1.0

        var backupsRoot = Path.Combine(cbtRoot, "backups", "system-backups");
        Directory.CreateDirectory(backupsRoot);

        var nextIndex = GetNextBackupIndex(backupsRoot);
        var backupFolderName = $"bckup_cbt_{nextIndex}";
        var destRoot = Path.Combine(backupsRoot, backupFolderName);
        Directory.CreateDirectory(destRoot);

        var zipPath = Path.Combine(backupsRoot, $"{backupFolderName}.zip");
        var downloadFileName = $"BKUPCBT_{DateTime.Now:dd_MMM_yy_HH_mm}.zip";

        // Copy everything (except the backups folder to avoid recursion), include DB backup, then zip and download.
        try
        {
            await Task.Run(() => CopyDirectoryRecursive(cbtRoot, destRoot, skipTopLevelFolderName: "backups"));

            var dbBackupInfoFile = Path.Combine(destRoot, "database", "backup-info.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(dbBackupInfoFile)!);
            var dbBakTarget = Path.Combine(destRoot, "database", "CBT_V1_full.bak");

            string dbBackupMessage;
            try
            {
                dbBackupMessage = await CreateSqlServerDatabaseBackupAsync(dbBakTarget);
            }
            catch (Exception ex)
            {
                dbBackupMessage = $"Database backup could not be included.\nReason: {ex.Message}\nCreatedAtUtc: {DateTime.UtcNow:O}";
            }
            await System.IO.File.WriteAllTextAsync(dbBackupInfoFile, dbBackupMessage);

            if (System.IO.File.Exists(zipPath))
            {
                System.IO.File.Delete(zipPath);
            }
            ZipFile.CreateFromDirectory(destRoot, zipPath, CompressionLevel.Fastest, includeBaseDirectory: true);

            return PhysicalFile(zipPath, "application/zip", downloadFileName);
        }
        catch (Exception ex)
        {
            TempData["AdminError"] = $"Files backup failed: {ex.Message}";
            return Redirect("/admin/manage/settings");
        }
    }

    [HttpPost("settings/change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeAdminPassword(string currentPassword, string newPassword, string confirmPassword)
    {
        var adminId = int.TryParse(User.FindFirst("sub")?.Value, out var parsed) ? parsed : 0;
        if (adminId <= 0)
        {
            TempData["AdminError"] = "Invalid session. Please login again.";
            return Redirect("/admin/manage/settings");
        }

        var admin = await _db.Admins.FirstOrDefaultAsync(x => x.AdminId == adminId && x.IsActive);
        if (admin is null)
        {
            TempData["AdminError"] = "Admin account not found.";
            return Redirect("/admin/manage/settings");
        }

        if (!_passwords.Verify(currentPassword ?? "", admin.PasswordHash, admin.PasswordSalt))
        {
            TempData["AdminError"] = "Current password is incorrect.";
            return Redirect("/admin/manage/settings");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Trim().Length < 8)
        {
            TempData["AdminError"] = "New password must be at least 8 characters.";
            return Redirect("/admin/manage/settings");
        }

        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        {
            TempData["AdminError"] = "New password and confirm password do not match.";
            return Redirect("/admin/manage/settings");
        }

        var (hash, salt) = _passwords.HashPassword(newPassword);
        admin.PasswordHash = hash;
        admin.PasswordSalt = salt;
        admin.MustChangePassword = false;
        await _db.SaveChangesAsync();

        TempData["AdminOk"] = "Password changed successfully.";
        return Redirect("/admin/manage/settings");
    }

    [HttpGet("hierarchy")]
    public async Task<IActionResult> Hierarchy()
    {
        await LoadAdminDataAsync();
        return View("~/Views/Admin/Management/Hierarchy.cshtml");
    }

    [HttpGet("question-bank")]
    public async Task<IActionResult> QuestionBank()
    {
        await LoadAdminDataAsync();
        return View("~/Views/Admin/Management/QuestionBank.cshtml");
    }

    [HttpGet("recent-questions")]
    public async Task<IActionResult> RecentQuestions()
    {
        await LoadAdminDataAsync();
        return View("~/Views/Admin/Management/RecentQuestions.cshtml");
    }

    [HttpGet("faculty-approval")]
    public async Task<IActionResult> FacultyApproval()
    {
        await LoadAdminDataAsync();
        return View("~/Views/Admin/Management/FacultyApproval.cshtml");
    }

    [HttpGet("guest-approval")]
    public async Task<IActionResult> GuestApproval()
    {
        await LoadAdminDataAsync();
        return View("~/Views/Admin/Management/GuestApproval.cshtml");
    }

    [HttpGet("schedule-tests")]
    public async Task<IActionResult> ScheduleTests()
    {
        await LoadAdminDataAsync();
        return View("~/Views/Admin/Management/ScheduleTests.cshtml");
    }

    [HttpGet("enrolled-users")]
    public async Task<IActionResult> EnrolledUsers()
    {
        ViewBag.Students = await _db.Students.OrderByDescending(x => x.StudentId).Take(500).ToListAsync();
        ViewBag.BranchMap = await _db.Branches.ToDictionaryAsync(x => x.BranchId, x => x.BranchName);

        ViewBag.FacultyUsers = await (from ur in _db.UserRoles
                                      join r in _db.Roles on ur.RoleId equals r.RoleId
                                      join u in _db.UserAccounts on ur.UserId equals u.UserId
                                      where r.RoleCode == "FACULTY"
                                      orderby u.UserId descending
                                      select u).Take(500).ToListAsync();
        ViewBag.FacultyRoleStatus = await (from ur in _db.UserRoles
                                           join r in _db.Roles on ur.RoleId equals r.RoleId
                                           where r.RoleCode == "FACULTY"
                                           select new { ur.UserId, ur.IsActive }).ToDictionaryAsync(x => x.UserId, x => x.IsActive);

        ViewBag.GuestUsers = await (from ur in _db.UserRoles
                                    join r in _db.Roles on ur.RoleId equals r.RoleId
                                    join u in _db.UserAccounts on ur.UserId equals u.UserId
                                    where r.RoleCode == "GUEST"
                                    orderby u.UserId descending
                                    select u).Take(500).ToListAsync();
        ViewBag.GuestRoleStatus = await (from ur in _db.UserRoles
                                         join r in _db.Roles on ur.RoleId equals r.RoleId
                                         where r.RoleCode == "GUEST"
                                         select new { ur.UserId, ur.IsActive }).ToDictionaryAsync(x => x.UserId, x => x.IsActive);

        return View("~/Views/Admin/Management/EnrolledUsers.cshtml");
    }

    [HttpPost("branch")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBranch(string branchName)
    {
        if (!string.IsNullOrWhiteSpace(branchName))
        {
            _db.Branches.Add(new Branch { BranchName = branchName.Trim(), IsActive = true, CreatedAtUtc = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("branch/{id:int}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateBranch(int id, string branchName)
    {
        var row = await _db.Branches.FirstOrDefaultAsync(x => x.BranchId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");
        if (string.IsNullOrWhiteSpace(branchName))
        {
            TempData["AdminError"] = "Branch name is required.";
            return Redirect("/admin/manage/hierarchy");
        }

        row.BranchName = branchName.Trim();
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Branch updated.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("branch/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBranch(int id)
    {
        var row = await _db.Branches.FirstOrDefaultAsync(x => x.BranchId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");

        var hasChildren = await _db.Subjects.AnyAsync(x => x.BranchId == id);
        if (hasChildren)
        {
            TempData["AdminError"] = "Cannot delete branch. Remove linked subjects first.";
            return Redirect("/admin/manage/hierarchy");
        }

        _db.Branches.Remove(row);
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Branch deleted.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("subject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSubject(int branchId, string subjectName)
    {
        if (!string.IsNullOrWhiteSpace(subjectName))
        {
            _db.Subjects.Add(new Subject { BranchId = branchId, SubjectName = subjectName.Trim(), IsActive = true, CreatedAtUtc = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("subject/{id:int}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSubject(int id, int branchId, string subjectName)
    {
        var row = await _db.Subjects.FirstOrDefaultAsync(x => x.SubjectId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");
        if (string.IsNullOrWhiteSpace(subjectName))
        {
            TempData["AdminError"] = "Subject name is required.";
            return Redirect("/admin/manage/hierarchy");
        }
        row.BranchId = branchId;
        row.SubjectName = subjectName.Trim();
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Subject updated.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("subject/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        var row = await _db.Subjects.FirstOrDefaultAsync(x => x.SubjectId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");

        var hasChildren = await _db.Syllabi.AnyAsync(x => x.SubjectId == id);
        var hasPendingQuestions = await _db.PendingQuestions.AnyAsync(x => x.SubjectId == id);
        if (hasChildren || hasPendingQuestions)
        {
            TempData["AdminError"] = hasChildren
                ? "Cannot delete subject. Remove linked syllabi first."
                : "Cannot delete subject. There are pending questions linked to this subject.";
            return Redirect("/admin/manage/hierarchy");
        }

        _db.Subjects.Remove(row);
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Subject deleted.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("syllabus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSyllabus(int subjectId, string syllabusName)
    {
        if (!string.IsNullOrWhiteSpace(syllabusName))
        {
            _db.Syllabi.Add(new Syllabus { SubjectId = subjectId, SyllabusName = syllabusName.Trim(), IsActive = true, CreatedAtUtc = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("syllabus/{id:int}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSyllabus(int id, int subjectId, string syllabusName)
    {
        var row = await _db.Syllabi.FirstOrDefaultAsync(x => x.SyllabusId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");
        if (string.IsNullOrWhiteSpace(syllabusName))
        {
            TempData["AdminError"] = "Syllabus name is required.";
            return Redirect("/admin/manage/hierarchy");
        }
        row.SubjectId = subjectId;
        row.SyllabusName = syllabusName.Trim();
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Syllabus updated.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("syllabus/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSyllabus(int id)
    {
        var row = await _db.Syllabi.FirstOrDefaultAsync(x => x.SyllabusId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");

        var hasChildren = await _db.Sections.AnyAsync(x => x.SyllabusId == id);
        if (hasChildren)
        {
            TempData["AdminError"] = "Cannot delete syllabus. Remove linked sections first.";
            return Redirect("/admin/manage/hierarchy");
        }

        _db.Syllabi.Remove(row);
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Syllabus deleted.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("section")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSection(int syllabusId, string sectionName)
    {
        if (!string.IsNullOrWhiteSpace(sectionName))
        {
            _db.Sections.Add(new Section { SyllabusId = syllabusId, SectionName = sectionName.Trim(), IsActive = true, CreatedAtUtc = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("section/{id:int}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSection(int id, int syllabusId, string sectionName)
    {
        var row = await _db.Sections.FirstOrDefaultAsync(x => x.SectionId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");
        if (string.IsNullOrWhiteSpace(sectionName))
        {
            TempData["AdminError"] = "Section name is required.";
            return Redirect("/admin/manage/hierarchy");
        }
        row.SyllabusId = syllabusId;
        row.SectionName = sectionName.Trim();
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Section updated.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("section/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSection(int id)
    {
        var row = await _db.Sections.FirstOrDefaultAsync(x => x.SectionId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");

        var hasChildren = await _db.Chapters.AnyAsync(x => x.SectionId == id);
        if (hasChildren)
        {
            TempData["AdminError"] = "Cannot delete section. Remove linked chapters first.";
            return Redirect("/admin/manage/hierarchy");
        }

        _db.Sections.Remove(row);
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Section deleted.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("chapter")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddChapter(int sectionId, string chapterName)
    {
        if (!string.IsNullOrWhiteSpace(chapterName))
        {
            _db.Chapters.Add(new Chapter { SectionId = sectionId, ChapterName = chapterName.Trim(), IsActive = true, CreatedAtUtc = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("chapter/{id:int}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateChapter(int id, int sectionId, string chapterName)
    {
        var row = await _db.Chapters.FirstOrDefaultAsync(x => x.ChapterId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");
        if (string.IsNullOrWhiteSpace(chapterName))
        {
            TempData["AdminError"] = "Chapter name is required.";
            return Redirect("/admin/manage/hierarchy");
        }
        row.SectionId = sectionId;
        row.ChapterName = chapterName.Trim();
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Chapter updated.";
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("chapter/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChapter(int id)
    {
        var row = await _db.Chapters.FirstOrDefaultAsync(x => x.ChapterId == id);
        if (row is null) return Redirect("/admin/manage/hierarchy");

        var hasQuestions = await _db.Questions.AnyAsync(x => x.ChapterId == id);
        var hasPendingQuestions = await _db.PendingQuestions.AnyAsync(x => x.ChapterId == id);
        if (hasQuestions || hasPendingQuestions)
        {
            TempData["AdminError"] = hasQuestions
                ? "Cannot delete chapter. Remove linked approved questions first."
                : "Cannot delete chapter. Remove linked pending questions first.";
            return Redirect("/admin/manage/hierarchy");
        }

        _db.Chapters.Remove(row);
        try
        {
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Chapter deleted.";
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FK_PendingQuestions_Chapters", StringComparison.OrdinalIgnoreCase) == true
                                           || ex.InnerException?.Message.Contains("FK_Questions_Chapters", StringComparison.OrdinalIgnoreCase) == true)
        {
            TempData["AdminError"] = "Cannot delete chapter. It is linked to pending/approved questions.";
        }
        return Redirect("/admin/manage/hierarchy");
    }

    [HttpPost("question")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQuestion(int chapterId, byte difficultyLevel, string questionText, string optionA, string optionB, string optionC, string optionD, string correctAnswer)
    {
        var validationError = ValidateQuestion(questionText, optionA, optionB, optionC, optionD, correctAnswer, difficultyLevel);
        if (validationError is not null)
        {
            TempData["AdminError"] = validationError;
            return Redirect("/admin/manage/question-bank");
        }

        _db.Questions.Add(new Question
        {
            ChapterId = chapterId,
            DifficultyLevel = difficultyLevel,
            QuestionText = NormalizeQuestionText(questionText),
            OptionA = NormalizeQuestionText(optionA),
            OptionB = NormalizeQuestionText(optionB),
            OptionC = NormalizeQuestionText(optionC),
            OptionD = NormalizeQuestionText(optionD),
            CorrectAnswer = correctAnswer.Trim().ToUpperInvariant(),
            Status = "Approved",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Question added successfully.";
        return Redirect("/admin/manage/question-bank");
    }

    [HttpPost("question/{id:long}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(long id)
    {
        var q = await _db.Questions.FirstOrDefaultAsync(x => x.QuestionId == id);
        if (q is not null)
        {
            var usedInTests = await _db.TestQuestions.AnyAsync(x => x.QuestionId == id);
            if (usedInTests)
            {
                TempData["AdminError"] = "This question is already used in one or more student tests, so it cannot be deleted from database.";
                return Redirect("/admin/manage/recent-questions");
            }

            var scheduledLinks = await _db.ScheduledTestQuestions.Where(x => x.QuestionId == id).ToListAsync();
            if (scheduledLinks.Count > 0)
            {
                _db.ScheduledTestQuestions.RemoveRange(scheduledLinks);
            }

            _db.Questions.Remove(q);
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Question deleted permanently from database.";
        }
        return Redirect("/admin/manage/recent-questions");
    }

    [HttpPost("question/{id:long}/deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateQuestion(long id)
    {
        var q = await _db.Questions.FirstOrDefaultAsync(x => x.QuestionId == id);
        if (q is null)
        {
            return Redirect("/admin/manage/recent-questions");
        }

        q.IsActive = false;
        q.UpdatedAtUtc = DateTime.UtcNow;

        // Ensure disabled questions are not picked in future scheduled papers.
        var scheduledLinks = await _db.ScheduledTestQuestions.Where(x => x.QuestionId == id).ToListAsync();
        if (scheduledLinks.Count > 0)
        {
            _db.ScheduledTestQuestions.RemoveRange(scheduledLinks);
        }

        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Question disabled. It will not appear in upcoming exams.";
        return Redirect("/admin/manage/recent-questions");
    }

    [HttpPost("question/{id:long}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuestion(long id, byte difficultyLevel, string questionText, string optionA, string optionB, string optionC, string optionD, string correctAnswer)
    {
        var q = await _db.Questions.FirstOrDefaultAsync(x => x.QuestionId == id);
        if (q is null)
        {
            TempData["AdminError"] = "Question not found.";
            return Redirect("/admin/manage/recent-questions");
        }

        var usedInTests = await _db.TestQuestions.AnyAsync(x => x.QuestionId == id);
        if (usedInTests)
        {
            TempData["AdminError"] = "This question already appeared in an examination, so it cannot be updated.";
            return Redirect("/admin/manage/recent-questions");
        }

        var validationError = ValidateQuestion(questionText, optionA, optionB, optionC, optionD, correctAnswer, difficultyLevel);
        if (validationError is not null)
        {
            TempData["AdminError"] = validationError;
            return Redirect("/admin/manage/recent-questions");
        }

        q.DifficultyLevel = difficultyLevel;
        q.QuestionText = NormalizeQuestionText(questionText);
        q.OptionA = NormalizeQuestionText(optionA);
        q.OptionB = NormalizeQuestionText(optionB);
        q.OptionC = NormalizeQuestionText(optionC);
        q.OptionD = NormalizeQuestionText(optionD);
        q.CorrectAnswer = correctAnswer.Trim().ToUpperInvariant();
        q.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["AdminOk"] = "Question updated.";
        return Redirect("/admin/manage/recent-questions");
    }

    [HttpGet("upload-template")]
    public IActionResult DownloadUploadTemplate()
    {
        const string csv = "DifficultyLevel,QuestionText,OptionA,OptionB,OptionC,OptionD,CorrectAnswer\n";
        var templateFileName = $"blk_tmplt_{DateTime.Now:dd_MM_yyyy_HH_mm}.csv";
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", templateFileName);
    }

    [HttpPost("upload")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadQuestions(IFormFile uploadFile, int branchId, int subjectId, int syllabusId, int sectionId, int chapterId)
    {
        if (uploadFile is null || uploadFile.Length == 0)
        {
            TempData["AdminError"] = "Please choose a CSV file.";
            return Redirect("/admin/manage/question-bank");
        }

        var selectedHierarchyValid = await (from ch in _db.Chapters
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
        if (!selectedHierarchyValid)
        {
            TempData["AdminError"] = "Selected hierarchy is invalid for bulk upload.";
            return Redirect("/admin/manage/question-bank");
        }

        var adminId = int.TryParse(User.FindFirst("sub")?.Value, out var parsed) ? parsed : 1;
        var upload = new QuestionUpload
        {
            UploadedByAdminId = adminId,
            OriginalFileName = uploadFile.FileName,
            UploadedAtUtc = DateTime.UtcNow,
            Status = "PendingApproval"
        };
        _db.QuestionUploads.Add(upload);
        await _db.SaveChangesAsync();
        var backupFileName = await SaveUploadBackupAsync(uploadFile, $"admin_{adminId}");

        try
        {
            using var reader = new StreamReader(uploadFile.OpenReadStream(), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var header = await reader.ReadLineAsync(); // header
            if (string.IsNullOrWhiteSpace(header))
            {
                TempData["AdminError"] = "Uploaded file is empty.";
                return Redirect("/admin/manage/question-bank");
            }
            var delimiter = DetectDelimiter(header);
            if (!HasExpectedBulkHeader(header, delimiter))
            {
                TempData["AdminError"] = "Invalid template format. Use the downloaded template: DifficultyLevel,QuestionText,OptionA,OptionB,OptionC,OptionD,CorrectAnswer";
                return Redirect("/admin/manage/question-bank");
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

                if (string.IsNullOrWhiteSpace(parts[1])) { continue; } // skip fully empty/malformed question rows

                var diff = byte.TryParse(parts[0], out var diffRaw) ? diffRaw : (byte)1;
                var qText = NormalizeQuestionText(Clamp(parts[1], 4000));
                var a = NormalizeQuestionText(Clamp(parts[2], 1000));
                var b = NormalizeQuestionText(Clamp(parts[3], 1000));
                var c = NormalizeQuestionText(Clamp(parts[4], 1000));
                var dOpt = NormalizeQuestionText(Clamp(parts[5], 1000));
                var ans = NormalizeAnswer(parts[6]);
                var err = ValidateQuestion(qText, a, b, c, dOpt, ans, diff);

                _db.QuestionUploadItems.Add(new QuestionUploadItem
                {
                    UploadId = upload.UploadId,
                    ChapterId = chapterId,
                    DifficultyLevel = diff,
                    QuestionText = qText,
                    OptionA = a,
                    OptionB = b,
                    OptionC = c,
                    OptionD = dOpt,
                    CorrectAnswer = ans,
                    ValidationStatus = err is null ? "Valid" : "Invalid",
                    ValidationMessage = err,
                    ApprovalStatus = "PendingApproval"
                });
                imported++;
            }
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = $"Upload processed. Data rows read: {totalRows}, imported: {imported}, skipped: {skipped}. Backup created: {backupFileName}. Approve valid rows from pending approval.";
        }
        catch (DbUpdateException ex)
        {
            TempData["AdminError"] = $"Upload failed due to invalid row format. Please verify CSV columns and values. Details: {ex.InnerException?.Message ?? ex.Message}";
        }
        return Redirect("/admin/manage/question-bank");
    }

    [HttpPost("approve-upload-item/{itemId:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveUploadItem(long itemId)
    {
        var item = await _db.QuestionUploadItems.FirstOrDefaultAsync(x => x.UploadItemId == itemId);
        if (item is null || item.ValidationStatus != "Valid" || item.ApprovalStatus != "PendingApproval")
        {
            return Redirect("/admin/manage/question-bank");
        }

        _db.Questions.Add(new Question
        {
            ChapterId = item.ChapterId,
            DifficultyLevel = item.DifficultyLevel,
            QuestionText = NormalizeQuestionText(item.QuestionText),
            OptionA = NormalizeQuestionText(item.OptionA),
            OptionB = NormalizeQuestionText(item.OptionB),
            OptionC = NormalizeQuestionText(item.OptionC),
            OptionD = NormalizeQuestionText(item.OptionD),
            CorrectAnswer = item.CorrectAnswer.Trim().ToUpperInvariant(),
            Status = "Approved",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });

        item.ApprovalStatus = "Approved";
        item.ApprovedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Redirect("/admin/manage/question-bank");
    }

    [HttpPost("assign-role")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(int userId, int roleId)
    {
        var exists = await _db.UserRoles.AnyAsync(x => x.UserId == userId && x.RoleId == roleId);
        if (!exists)
        {
            _db.UserRoles.Add(new UserRole
            {
                UserId = userId,
                RoleId = roleId,
                AssignedAtUtc = DateTime.UtcNow,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Role assigned.";
        }
        return Redirect("/admin/manage");
    }

    [HttpPost("approve-faculty/{userId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveFaculty(int userId)
    {
        var row = await (from ur in _db.UserRoles
                         join r in _db.Roles on ur.RoleId equals r.RoleId
                         where ur.UserId == userId && r.RoleCode == "FACULTY"
                         select ur).FirstOrDefaultAsync();
        if (row is not null)
        {
            row.IsActive = true;
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Faculty account approved.";
        }
        return Redirect("/admin/manage/faculty-approval");
    }

    [HttpPost("revoke-faculty/{userId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeFaculty(int userId)
    {
        var row = await (from ur in _db.UserRoles
                         join r in _db.Roles on ur.RoleId equals r.RoleId
                         where ur.UserId == userId && r.RoleCode == "FACULTY" && ur.IsActive
                         select ur).FirstOrDefaultAsync();
        if (row is not null)
        {
            row.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Faculty login access removed.";
        }
        return Redirect("/admin/manage/faculty-approval");
    }

    [HttpPost("reject-faculty/{userId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectFaculty(int userId)
    {
        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.UserId == userId);
        var hasPendingFacultyRole = await (from ur in _db.UserRoles
                                           join r in _db.Roles on ur.RoleId equals r.RoleId
                                           where ur.UserId == userId && r.RoleCode == "FACULTY" && !ur.IsActive
                                           select ur.UserRoleId).AnyAsync();
        if (user is not null && hasPendingFacultyRole)
        {
            var allRoles = await _db.UserRoles.Where(x => x.UserId == userId).ToListAsync();
            _db.UserRoles.RemoveRange(allRoles);
            await _db.SaveChangesAsync();

            _db.UserAccounts.Remove(user);
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Faculty registration rejected and removed.";
        }
        return Redirect("/admin/manage/faculty-approval");
    }

    [HttpPost("reject-guest/{userId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectGuest(int userId)
    {
        var user = await _db.UserAccounts.FirstOrDefaultAsync(x => x.UserId == userId);
        var hasPendingGuestRole = await (from ur in _db.UserRoles
                                         join r in _db.Roles on ur.RoleId equals r.RoleId
                                         where ur.UserId == userId && r.RoleCode == "GUEST" && !ur.IsActive
                                         select ur.UserRoleId).AnyAsync();
        if (user is not null && hasPendingGuestRole)
        {
            var allRoles = await _db.UserRoles.Where(x => x.UserId == userId).ToListAsync();
            _db.UserRoles.RemoveRange(allRoles);
            await _db.SaveChangesAsync();

            _db.UserAccounts.Remove(user);
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Guest registration rejected and removed.";
        }
        return Redirect("/admin/manage/guest-approval");
    }

    [HttpPost("approve-guest/{userId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveGuest(int userId)
    {
        var row = await (from ur in _db.UserRoles
                         join r in _db.Roles on ur.RoleId equals r.RoleId
                         where ur.UserId == userId && r.RoleCode == "GUEST" && !ur.IsActive
                         select ur).FirstOrDefaultAsync();
        if (row is not null)
        {
            row.IsActive = true;
            row.AssignedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Guest account approved.";
        }
        return Redirect("/admin/manage/guest-approval");
    }

    [HttpPost("revoke-guest/{userId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeGuest(int userId)
    {
        var row = await (from ur in _db.UserRoles
                         join r in _db.Roles on ur.RoleId equals r.RoleId
                         where ur.UserId == userId && r.RoleCode == "GUEST" && ur.IsActive
                         select ur).FirstOrDefaultAsync();
        if (row is not null)
        {
            row.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Guest login access removed.";
        }
        return Redirect("/admin/manage/guest-approval");
    }

    [HttpPost("schedule-test")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ScheduleTest(string title, List<int>? branchIds, List<int>? subjectIds, List<int>? syllabusIds, List<int>? sectionIds, List<int>? chapterIds, int durationMinutes, int totalQuestions, DateTime startAtUtc, DateTime endAtUtc)
    {
        var startUtc = ToUtcFromLocalInput(startAtUtc);
        var endUtc = ToUtcFromLocalInput(endAtUtc);

        if (string.IsNullOrWhiteSpace(title) || endUtc <= startUtc)
        {
            TempData["AdminError"] = "Please provide valid schedule details.";
            return Redirect("/admin/manage/schedule-tests");
        }

        durationMinutes = durationMinutes is 5 or 15 or 30 or 60 ? durationMinutes : 15;
        totalQuestions = Math.Clamp(totalQuestions, 5, 200);
        var adminId = int.TryParse(User.FindFirst("sub")?.Value, out var parsed) ? parsed : 1;

        branchIds = (branchIds ?? new List<int>()).Distinct().ToList();
        subjectIds = (subjectIds ?? new List<int>()).Distinct().ToList();
        syllabusIds = (syllabusIds ?? new List<int>()).Distinct().ToList();
        sectionIds = (sectionIds ?? new List<int>()).Distinct().ToList();
        chapterIds = (chapterIds ?? new List<int>()).Distinct().ToList();

        if (branchIds.Count > 0)
        {
            var branchValidCount = await _db.Branches.CountAsync(x => branchIds.Contains(x.BranchId) && x.IsActive);
            if (branchValidCount != branchIds.Count)
            {
                TempData["AdminError"] = "Selected branch is invalid.";
                return Redirect("/admin/manage/schedule-tests");
            }
        }
        if (subjectIds.Count > 0)
        {
            var subjectValidCount = await _db.Subjects.CountAsync(x => subjectIds.Contains(x.SubjectId) && x.IsActive && (branchIds.Count == 0 || branchIds.Contains(x.BranchId)));
            if (subjectValidCount != subjectIds.Count)
            {
                TempData["AdminError"] = "Selected subject is invalid for selected branch.";
                return Redirect("/admin/manage/schedule-tests");
            }
        }
        if (syllabusIds.Count > 0)
        {
            var syllabusValidCount = await _db.Syllabi.CountAsync(x => syllabusIds.Contains(x.SyllabusId) && x.IsActive && (subjectIds.Count == 0 || subjectIds.Contains(x.SubjectId)));
            if (syllabusValidCount != syllabusIds.Count)
            {
                TempData["AdminError"] = "Selected syllabus is invalid for selected subject.";
                return Redirect("/admin/manage/schedule-tests");
            }
        }
        if (sectionIds.Count > 0)
        {
            var sectionValidCount = await _db.Sections.CountAsync(x => sectionIds.Contains(x.SectionId) && x.IsActive && (syllabusIds.Count == 0 || syllabusIds.Contains(x.SyllabusId)));
            if (sectionValidCount != sectionIds.Count)
            {
                TempData["AdminError"] = "Selected section is invalid for selected syllabus.";
                return Redirect("/admin/manage/schedule-tests");
            }
        }
        if (chapterIds.Count > 0)
        {
            var chapterValidCount = await (from ch in _db.Chapters
                                           join sec in _db.Sections on ch.SectionId equals sec.SectionId
                                           join syl in _db.Syllabi on sec.SyllabusId equals syl.SyllabusId
                                           join sub in _db.Subjects on syl.SubjectId equals sub.SubjectId
                                           where chapterIds.Contains(ch.ChapterId)
                                                 && ch.IsActive
                                                 && sec.IsActive
                                                 && syl.IsActive
                                                 && sub.IsActive
                                                 && (sectionIds.Count == 0 || sectionIds.Contains(sec.SectionId))
                                                 && (syllabusIds.Count == 0 || syllabusIds.Contains(syl.SyllabusId))
                                                 && (subjectIds.Count == 0 || subjectIds.Contains(sub.SubjectId))
                                                 && (branchIds.Count == 0 || branchIds.Contains(sub.BranchId))
                                           select ch.ChapterId).Distinct().CountAsync();
            if (chapterValidCount != chapterIds.Count)
            {
                TempData["AdminError"] = "Selected chapter is invalid for selected hierarchy.";
                return Redirect("/admin/manage/schedule-tests");
            }
        }

        var candidateQuestionIdsQuery = from q in _db.Questions
                                        join ch in _db.Chapters on q.ChapterId equals ch.ChapterId
                                        join sec in _db.Sections on ch.SectionId equals sec.SectionId
                                        join syl in _db.Syllabi on sec.SyllabusId equals syl.SyllabusId
                                        join sub in _db.Subjects on syl.SubjectId equals sub.SubjectId
                                        where q.IsActive && q.Status == "Approved"
                                              && ch.IsActive && sec.IsActive && syl.IsActive && sub.IsActive
                                              && (branchIds.Count == 0 || branchIds.Contains(sub.BranchId))
                                              && (subjectIds.Count == 0 || subjectIds.Contains(sub.SubjectId))
                                              && (syllabusIds.Count == 0 || syllabusIds.Contains(syl.SyllabusId))
                                              && (sectionIds.Count == 0 || sectionIds.Contains(sec.SectionId))
                                              && (chapterIds.Count == 0 || chapterIds.Contains(ch.ChapterId))
                                        select q.QuestionId;

        var candidateQuestionIds = await candidateQuestionIdsQuery
            .Distinct()
            .ToListAsync();

        var selectedPaperIds = candidateQuestionIds
            .OrderBy(_ => Guid.NewGuid())
            .Take(totalQuestions)
            .ToList();

        if (selectedPaperIds.Count == 0)
        {
            TempData["AdminError"] = "No approved questions found for selected hierarchy combination.";
            return Redirect("/admin/manage/schedule-tests");
        }

        var schedule = new ScheduledTest
        {
            Title = title.Trim(),
            BranchId = branchIds.Count == 1 ? branchIds[0] : null,
            SubjectId = subjectIds.Count == 1 ? subjectIds[0] : null,
            SyllabusId = syllabusIds.Count == 1 ? syllabusIds[0] : null,
            SectionId = sectionIds.Count == 1 ? sectionIds[0] : null,
            ChapterId = chapterIds.Count == 1 ? chapterIds[0] : null,
            DurationMinutes = durationMinutes,
            TotalQuestions = selectedPaperIds.Count,
            StartAtUtc = startUtc,
            EndAtUtc = endUtc,
            IsActive = true,
            CreatedByAdminId = adminId,
            CreatedAtUtc = DateTime.UtcNow
        };
        _db.ScheduledTests.Add(schedule);
        await _db.SaveChangesAsync();

        _db.ScheduledTestQuestions.AddRange(selectedPaperIds.Select(id => new ScheduledTestQuestion
        {
            ScheduledTestId = schedule.ScheduledTestId,
            QuestionId = id
        }));
        await _db.SaveChangesAsync();

        TempData["AdminOk"] = "Test scheduled successfully.";
        return Redirect("/admin/manage/schedule-tests");
    }

    [HttpPost("schedule-test/{id:long}/deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateSchedule(long id)
    {
        var row = await _db.ScheduledTests.FirstOrDefaultAsync(x => x.ScheduledTestId == id);
        if (row is not null)
        {
            row.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["AdminOk"] = "Scheduled test deactivated.";
        }
        return Redirect("/admin/manage/schedule-tests");
    }

    private static string? ValidateQuestion(string q, string a, string b, string c, string d, string ans, byte difficulty)
    {
        if (string.IsNullOrWhiteSpace(q) || string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || string.IsNullOrWhiteSpace(c) || string.IsNullOrWhiteSpace(d))
        {
            return "Question and all options are required.";
        }
        if (difficulty is < 1 or > 5) { return "Difficulty must be between 1 and 5."; }
        if (!new[] { "A", "B", "C", "D" }.Contains((ans ?? "").Trim().ToUpperInvariant()))
        {
            return "Correct answer must be A/B/C/D.";
        }
        return null;
    }

    private static List<string> ParseCsvLine(string line, char delimiter)
    {
        var normalizedLine = (line ?? "").Trim();
        // Some editors export each full row wrapped in quotes:
        // "1,2,Question,...,B"
        // Remove only the outer wrapping quotes so normal CSV parsing can proceed.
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

    private async Task LoadAdminDataAsync()
    {
        ViewBag.Branches = await _db.Branches.OrderBy(x => x.BranchName).ToListAsync();
        ViewBag.Subjects = await _db.Subjects.OrderBy(x => x.SubjectName).ToListAsync();
        ViewBag.Syllabi = await _db.Syllabi.OrderBy(x => x.SyllabusName).ToListAsync();
        ViewBag.Sections = await _db.Sections.OrderBy(x => x.SectionName).ToListAsync();
        ViewBag.Chapters = await _db.Chapters.OrderBy(x => x.ChapterName).ToListAsync();

        ViewBag.RecentQuestions = await _db.Questions
            .OrderByDescending(x => x.QuestionId)
            .Take(20)
            .ToListAsync();

        ViewBag.PendingUploadItems = await _db.QuestionUploadItems
            .Where(x => x.ApprovalStatus == "PendingApproval")
            .OrderByDescending(x => x.UploadItemId)
            .Take(100)
            .ToListAsync();

        ViewBag.UserAccounts = await _db.UserAccounts.OrderByDescending(x => x.UserId).Take(100).ToListAsync();
        ViewBag.Roles = await _db.Roles.Where(x => x.IsActive).OrderBy(x => x.RoleName).ToListAsync();
        ViewBag.PendingFacultyUsers = await (from ur in _db.UserRoles
                                             join r in _db.Roles on ur.RoleId equals r.RoleId
                                             join u in _db.UserAccounts on ur.UserId equals u.UserId
                                             where r.RoleCode == "FACULTY" && !ur.IsActive
                                             orderby ur.AssignedAtUtc descending
                                             select u).Take(100).ToListAsync();
        ViewBag.ActiveFacultyUsers = await (from ur in _db.UserRoles
                                            join r in _db.Roles on ur.RoleId equals r.RoleId
                                            join u in _db.UserAccounts on ur.UserId equals u.UserId
                                            where r.RoleCode == "FACULTY" && ur.IsActive
                                            orderby ur.AssignedAtUtc descending
                                            select u).Take(100).ToListAsync();
        ViewBag.PendingGuestUsers = await (from ur in _db.UserRoles
                                           join r in _db.Roles on ur.RoleId equals r.RoleId
                                           join u in _db.UserAccounts on ur.UserId equals u.UserId
                                           where r.RoleCode == "GUEST" && !ur.IsActive
                                           orderby ur.AssignedAtUtc descending
                                           select u).Take(100).ToListAsync();
        ViewBag.ActiveGuestUsers = await (from ur in _db.UserRoles
                                          join r in _db.Roles on ur.RoleId equals r.RoleId
                                          join u in _db.UserAccounts on ur.UserId equals u.UserId
                                          where r.RoleCode == "GUEST" && ur.IsActive
                                          orderby ur.AssignedAtUtc descending
                                          select u).Take(100).ToListAsync();

        ViewBag.ScheduledTests = await _db.ScheduledTests.OrderByDescending(x => x.ScheduledTestId).Take(200).ToListAsync();
    }

    private static DateTime ToUtcFromLocalInput(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value, DateTimeKind.Local))
        };
    }

    private static int GetNextBackupIndex(string backupsRoot)
    {
        try
        {
            var existing = Directory.GetDirectories(backupsRoot, "bckup_cbt_*", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .Where(x => x is not null)
                .Select(x => x!.Replace("bckup_cbt_", "", StringComparison.OrdinalIgnoreCase))
                .Select(x => int.TryParse(x, out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            return existing + 1;
        }
        catch
        {
            return 1;
        }
    }

    private static void CopyDirectoryRecursive(string sourceDir, string destDir, string? skipTopLevelFolderName)
    {
        Directory.CreateDirectory(destDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var destPath = Path.Combine(destDir, Path.GetFileName(file));
            System.IO.File.Copy(file, destPath, overwrite: true);
        }

        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            var name = Path.GetFileName(dir);
            if (!string.IsNullOrWhiteSpace(skipTopLevelFolderName)
                && string.Equals(name, skipTopLevelFolderName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var destSub = Path.Combine(destDir, name);
            CopyDirectoryRecursive(dir, destSub, skipTopLevelFolderName: null);
        }
    }

    private async Task<string> CreateSqlServerDatabaseBackupAsync(string targetBakPath)
    {
        var connString = _db.Database.GetDbConnection().ConnectionString;
        var builder = new SqlConnectionStringBuilder(connString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("Database name is not configured in connection string.");
        }

        await using var conn = new SqlConnection(builder.ConnectionString);
        await conn.OpenAsync();

        var targetDir = Path.GetDirectoryName(targetBakPath) ?? throw new InvalidOperationException("Invalid backup target path.");
        Directory.CreateDirectory(targetDir);

        var escapedDbName = databaseName.Replace("]", "]]", StringComparison.Ordinal);
        var escapedTargetPath = targetBakPath.Replace("'", "''", StringComparison.Ordinal);

        // Try backup directly to project backup folder first.
        var directSql = $"BACKUP DATABASE [{escapedDbName}] TO DISK = N'{escapedTargetPath}' WITH INIT, COPY_ONLY, STATS = 5;";
        try
        {
            await using var directCmd = new SqlCommand(directSql, conn) { CommandTimeout = 0 };
            await directCmd.ExecuteNonQueryAsync();
            return $"Database backup completed.\nDatabase: {databaseName}\nProject backup path: {targetBakPath}\nCreatedAtUtc: {DateTime.UtcNow:O}";
        }
        catch
        {
            // Fallback: SQL instance default backup path.
            string? instanceBackupPath = null;
            await using (var pathCmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(4000));", conn))
            {
                instanceBackupPath = (await pathCmd.ExecuteScalarAsync())?.ToString();
            }

            if (string.IsNullOrWhiteSpace(instanceBackupPath))
            {
                throw;
            }

            var tempBakName = $"{databaseName}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.bak";
            var tempBakPath = Path.Combine(instanceBackupPath, tempBakName);
            var escapedTempBakPath = tempBakPath.Replace("'", "''", StringComparison.Ordinal);

            var fallbackSql = $"BACKUP DATABASE [{escapedDbName}] TO DISK = N'{escapedTempBakPath}' WITH INIT, COPY_ONLY, STATS = 5;";
            await using (var backupCmd = new SqlCommand(fallbackSql, conn) { CommandTimeout = 0 })
            {
                await backupCmd.ExecuteNonQueryAsync();
            }

            try
            {
                System.IO.File.Copy(tempBakPath, targetBakPath, overwrite: true);
                return $"Database backup completed.\nDatabase: {databaseName}\nSQL backup source: {tempBakPath}\nProject backup copy: {targetBakPath}\nCreatedAtUtc: {DateTime.UtcNow:O}";
            }
            catch (Exception copyEx)
            {
                return $"Database backup created in SQL Server default folder, but not copied into project backup.\nDatabase: {databaseName}\nSQL backup location: {tempBakPath}\nCopy failure: {copyEx.Message}\nCreatedAtUtc: {DateTime.UtcNow:O}";
            }
        }
    }

}

