using System.Data.Common;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.Internal;

namespace Getinge_Translation_Planner.Services;


public static class RoleNames
{
    public const string Requester = "Requester";
    public const int RequesterId = 3;
    public const string Coordinator = "Coordinator";
    public const int CoordinatorId = 2;
    public const string Admin = "Admin";
    public const int AdminId = 1;

    public static readonly string[] All = [Requester, Coordinator, Admin];
    public static readonly int[] AllId = [RequesterId, CoordinatorId, AdminId];
}

public class UserService(IDbContextFactory<AppDbContext> factory)
{   
    /// <summary>
    /// Creates a new user with the specified name and email, and saves it to the database.
    /// </summary>
    public async Task<User> CreateUserAsync(string name, string email)
    {
        if (string.IsNullOrWhiteSpace(name)) {
            throw new ArgumentException("a name must be given to create user", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("a user must have an email.");
        }

        if (!email.Contains("@"))
        {
            throw new ArgumentException("invalid email");
        }

        await using var db = await factory.CreateDbContextAsync(); // new db context

        var user = new User { Name = name.Trim(), Email = email, CreateTime = DateTime.UtcNow };
        db.Users.Add(user);

        await db.SaveChangesAsync();
        Console.WriteLine($"Created user {user.UserId}");

        return user;
    }

    /// <summary>
    /// Retrieves a list of all roles from the database.
    /// </summary>
    public async Task<List<Role>> GetRolesAsync() {
        await using var db = await factory.CreateDbContextAsync(); // new db context
        return await db.Roles.ToListAsync();
    }

    public async Task<List<User>> GetUsersAsync()
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context
        return await db.Users.ToListAsync();
    }

    public async Task<List<Role>> GetRolesForUserAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.Role).ToListAsync();
    }


    public async Task<bool> DeleteUserAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        var deleted = await db.Users.Where(u => u.UserId == userId).ExecuteDeleteAsync();
        
        return deleted > 0; // false if no user with the userId existed
    }

    public async Task<User?> GetUserByNameAsync(string name) //<xxx?> tells at runtime that it may return null. 
    {
        await using var db = await factory.CreateDbContextAsync(); //new db context
        var user = await db.Users.FirstOrDefaultAsync(u => u.Name == name);
        return user;
    }

    /// <summary>
    /// Retrieves a user by their ID from the database. Returns null if no user with the specified ID exists.
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    public async Task<User?> GetUserByIdAsync(int userId)
{
    await using var db = await factory.CreateDbContextAsync();
    return await db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
}

    /// <summary>
    /// Assigns a role to a user by creating an entry in the UserRoles table.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="roleId"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="KeyNotFoundException"></exception>
    public async Task AssignRoleAsync(int userId, int roleId)
    {
        if (!RoleNames.AllId.Contains(roleId)) {
            throw new ArgumentException($"unknown roleId: '{roleId}'", nameof(roleId)); 
        }

        await using var db = await factory.CreateDbContextAsync(); // new db context

        if (!await db.Users.AnyAsync(u => u.UserId == userId)) {
            throw new KeyNotFoundException($"user with id: '{userId}' does not exist");
        }

        if (!await db.Roles.AnyAsync(r => r.RoleId == roleId))
        {
            throw new KeyNotFoundException($"role with id: '{roleId}' does not exist");
        }

        if (await db.UserRoles.AnyAsync(userRole => userRole.UserId == userId && userRole.RoleId == roleId)) return; // return if user role entry already exists 

        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
        await db.SaveChangesAsync();

    }
}