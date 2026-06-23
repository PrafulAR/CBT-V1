namespace CBT.Web.Data.Entities;

public sealed class QuestionUpload
{
    public long UploadId { get; set; }
    public int UploadedByAdminId { get; set; }
    public string OriginalFileName { get; set; } = "";
    public DateTime UploadedAtUtc { get; set; }
    public string Status { get; set; } = "PendingApproval";
}

