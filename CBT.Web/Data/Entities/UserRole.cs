namespace CBT.Web.Data.Entities;

public sealed class UserRole
{
    public long UserRoleId { get; set; }
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public DateTime AssignedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}

