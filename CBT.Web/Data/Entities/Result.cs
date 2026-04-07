namespace CBT.Web.Data.Entities;

public sealed class Result
{
    public long ResultId { get; set; }
    public long TestId { get; set; }

    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int UnattemptedCount { get; set; }
    public int Score { get; set; }
    public int TimeTakenSeconds { get; set; }

    public DateTime ComputedAtUtc { get; set; }
}

