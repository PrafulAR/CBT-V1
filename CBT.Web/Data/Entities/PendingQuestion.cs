namespace CBT.Web.Data.Entities;

public sealed class PendingQuestion
{
    public long PendingQuestionId { get; set; }
    public int SubjectId { get; set; }
    public int ChapterId { get; set; }
    public string QuestionText { get; set; } = "";
    public string OptionA { get; set; } = "";
    public string OptionB { get; set; } = "";
    public string OptionC { get; set; } = "";
    public string OptionD { get; set; } = "";
    public string CorrectAnswer { get; set; } = "A";
    public byte DifficultyLevel { get; set; } = 1;
    public int CreatedByUserId { get; set; }
    public string Status { get; set; } = "Pending"; // Pending/Approved/Rejected
    public string? FacultyFeedback { get; set; }
    public int? ReviewedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

