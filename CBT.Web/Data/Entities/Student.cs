using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class Student
{
    public int StudentId { get; set; }

    [MaxLength(50)]
    public string? RegistrationNo { get; set; }

    [MaxLength(200)]
    public required string FullName { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    public int? BranchId { get; set; }

    [MaxLength(100)]
    public required string Username { get; set; }

    public required byte[] PasswordHash { get; set; }
    public required byte[] PasswordSalt { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
}

