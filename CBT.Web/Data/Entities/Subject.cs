using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Subject
{
    public int SubjectId { get; set; }
    public int BranchId { get; set; }

    [MaxLength(200)]
    public required string SubjectName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
}

