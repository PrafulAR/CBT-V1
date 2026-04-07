using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Branch
{
    public int BranchId { get; set; }

    [MaxLength(200)]
    public required string BranchName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
}

