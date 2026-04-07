using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Admin
{
    public int AdminId { get; set; }

    [MaxLength(100)]
    public required string Username { get; set; }

    public required byte[] PasswordHash { get; set; }
    public required byte[] PasswordSalt { get; set; }

    public bool MustChangePassword { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
}

