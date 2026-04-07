using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Section
{
    public int SectionId { get; set; }
    public int SyllabusId { get; set; }

    [MaxLength(200)]
    public required string SectionName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
}

