namespace CBT.Web.Data.Entities;

public sealed class TestQuestion
{
    public long TestQuestionId { get; set; }
    public long TestId { get; set; }
    public long QuestionId { get; set; }
    public int SequenceNo { get; set; }
}

