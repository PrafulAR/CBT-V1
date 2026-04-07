namespace CBT.Web.Data.Entities;

public sealed class StudentAnswer
{
    public long StudentAnswerId { get; set; }
    public long TestQuestionId { get; set; }

    public bool Visited { get; set; }
    public bool MarkedForReview { get; set; }
    public string? SelectedOption { get; set; } // "A"|"B"|"C"|"D"|null

    public DateTime? AnsweredAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

