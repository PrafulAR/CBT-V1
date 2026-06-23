namespace CBT.Web.Data.Entities;

public sealed class ScheduledTest
{
    public long ScheduledTestId { get; set; }
    public string Title { get; set; } = "";
    public int? BranchId { get; set; }
    public int? SubjectId { get; set; }
    public int? SyllabusId { get; set; }
    public int? SectionId { get; set; }
    public int? ChapterId { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedByAdminId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

