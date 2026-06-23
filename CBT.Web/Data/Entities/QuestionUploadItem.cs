namespace CBT.Web.Data.Entities;

public sealed class QuestionUploadItem
{
    public long UploadItemId { get; set; }
    public long UploadId { get; set; }
    public int ChapterId { get; set; }
    public byte DifficultyLevel { get; set; }
    public string QuestionText { get; set; } = "";
    public string OptionA { get; set; } = "";
    public string OptionB { get; set; } = "";
    public string OptionC { get; set; } = "";
    public string OptionD { get; set; } = "";
    public string CorrectAnswer { get; set; } = "A";
    public string ValidationStatus { get; set; } = "Pending";
    public string? ValidationMessage { get; set; }
    public string ApprovalStatus { get; set; } = "PendingApproval";
    public DateTime? ApprovedAtUtc { get; set; }
}

