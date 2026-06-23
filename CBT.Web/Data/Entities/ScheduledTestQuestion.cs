namespace CBT.Web.Data.Entities;

public sealed class ScheduledTestQuestion
{
    public long ScheduledTestQuestionId { get; set; }
    public long ScheduledTestId { get; set; }
    public long QuestionId { get; set; }
}
