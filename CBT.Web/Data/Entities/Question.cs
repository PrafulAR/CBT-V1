using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Question
{
    public long QuestionId { get; set; }
    public int ChapterId { get; set; }

    public byte DifficultyLevel { get; set; }

    public required string QuestionText { get; set; }

    [MaxLength(1000)]
    public required string OptionA { get; set; }
    [MaxLength(1000)]
    public required string OptionB { get; set; }
    [MaxLength(1000)]
    public required string OptionC { get; set; }
    [MaxLength(1000)]
    public required string OptionD { get; set; }

    [MaxLength(1)]
    public required string CorrectAnswer { get; set; } // "A"|"B"|"C"|"D"

    [MaxLength(30)]
    public string Status { get; set; } = "Approved"; // PendingApproval|Approved|Rejected

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

