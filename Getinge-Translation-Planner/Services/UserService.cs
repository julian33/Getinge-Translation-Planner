using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore;

namespace Getinge_Translation_Planner.Services;


public static class RoleNames
{
    public const string User = "User";
    public const string Coordinator = "Coordinator";
    public const string Admin = "Admin";

    public static readonly string[] All = [User, Coordinator, Admin];
}

public class UserService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<User> CreateUserAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) {
            throw new ArgumentException("a name must be given to create user", nameof(name));
        }

        await using var db = await factory.CreateDbContextAsync(); // new db context

        var user = new User { Name = name.Trim(), CreateTime = DateTime.UtcNow };
        db.Users.Add(user);

        await db.SaveChangesAsync();

        return user;
    }


    public async Task<bool> DeleteUserAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        var deleted = await db.Users.Where(u => u.UserId == userId).ExecuteDeleteAsync();
        
        return deleted > 0; // false if no user with the userId existed
    }


    public async Task AssignRoleAsync(int userId, string roleName)
    {
        if (!RoleNames.All.Contains(roleName)) {
            throw new ArgumentException($"unknown role: '{roleName}'", nameof(roleName)); 
        }

        await using var db = await factory.CreateDbContextAsync(); // new db context

        if (!await db.Users.AnyAsync(u => u.UserId == userId)) {
            throw new KeyNotFoundException($"user with id: '{userId}' does not exist");
        }

        var role = await db.Roles.SingleAsync(r => r.RoleName == roleName); // get role from db based on roleName

        if (await db.UserRoles.AnyAsync(userRole => userRole.UserId == userId && userRole.RoleId == role.RoleId)) return; // return if user role entry already exists 

        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = role.RoleId });
        await db.SaveChangesAsync();

    }
}