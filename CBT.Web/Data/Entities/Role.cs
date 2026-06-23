namespace CBT.Web.Data.Entities;

public sealed class Role
{
    public int RoleId { get; set; }
    public string RoleCode { get; set; } = ""; // ADMIN/FACULTY/GUEST/STUDENT
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

