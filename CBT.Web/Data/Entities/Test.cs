namespace CBT.Web.Data.Entities;

public sealed class Test
{
    public long TestId { get; set; }
    public long? ScheduledTestId { get; set; }
    public int StudentId { get; set; }

    public string Mode { get; set; } = "Learning"; // Learning|Exam

    public int? SubjectId { get; set; }

    public DateTime StartedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }

    public int DurationSeconds { get; set; }
    public int TotalQuestions { get; set; }

    public string Status { get; set; } = "InProgress"; // InProgress|Submitted

    public string? ClientMachineName { get; set; }
    public string? ClientIp { get; set; }
}

