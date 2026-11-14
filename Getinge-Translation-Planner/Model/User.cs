using System.ComponentModel.DataAnnotations;

namespace Getinge_Translation_Planner.Model;

public class User
{
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public DateTime CreateTime { get; set; }

    public string Email {get; set;} = "";
    public List<UserRole> UserRoles { get; set; } = [];
}

public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = "";

    public List<UserRole> UserRoles { get; set; } = [];
}

public class UserRole
{
    public int UserId { get; set; }     // FK + del af PK
    public User User { get; set; } = null!;

    public int RoleId { get; set; }     // FK + del af PK
    public Role Role { get; set; } = null!;
}

