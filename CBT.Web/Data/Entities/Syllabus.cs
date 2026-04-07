using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Syllabus
{
    public int SyllabusId { get; set; }
    public int SubjectId { get; set; }

    [MaxLength(200)]
    public required string SyllabusName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
}

