using Getinge_Translation_Planner.Model;
using Getinge_Translation_Planner.Data;
using Microsoft.EntityFrameworkCore; // needed for ToListAsync

namespace Getinge_Translation_Planner.Services;

public class RoleService
{

    private readonly AppDbContext db; // use actual AppDbContext

    public RoleService(AppDbContext db)
    {
        this.db = db;
    }

    //Add role specific permissions here. 
    private static readonly Dictionary<int, HashSet<Permission>> _permissions = new()
    {   
        [1] = new() { Permission.ViewAllProjects, Permission.EditProject, Permission.ManageUsers }, // Admin
        [2] = new() { Permission.ViewAllProjects, Permission.EditProject },                          // Advisor
        [3] = new() { Permission.EditProject }                                                       // Student
    };

    public async  Task<bool> CanAsync(User user, Permission p) //checks if the user has permission. 
    {
        List<Role> roles = await GetUserRolesAsync(user.UserId);
        return roles.Any(r => _permissions.TryGetValue(r.RoleId, out var set) && set.Contains(p)); //boolean expression that checks if the user has the permission.
    }
    public async Task<List<Role>> GetUserRolesAsync(int userId) //gets a list of the users roles. 
    {
        List<Role> roles = await db.UserRoles
        .Where(ur => ur.UserId == userId)
        .Join(db.Roles,
              ur => ur.RoleId,
              r => r.RoleId,
              (ur, r) => r)
        .ToListAsync();

        return roles; 
    }
}