using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Chapter
{
    public int ChapterId { get; set; }
    public int SectionId { get; set; }

    [MaxLength(250)]
    public required string ChapterName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
}

