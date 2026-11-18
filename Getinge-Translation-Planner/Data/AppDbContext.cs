using Microsoft.EntityFrameworkCore;
using Getinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore.Query.Internal;

namespace Getinge_Translation_Planner.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<WeeklyQuota> WeeklyQuotas => Set<WeeklyQuota>();
    public DbSet<QuotaSetting> QuotaSettings => Set<QuotaSetting>();
    public DbSet<TranslationTask> TranslationTask { get; set; } 
    public DbSet<TranslationItem> TranslationItem { get; set; } 

    protected override void OnModelCreating(ModelBuilder b)
    {   

    b.Entity<User>().HasKey(u => u.UserId);

    b.Entity<User>().HasData(
        new User {UserId = 1, Name = "Admin",Email = "admin@administrator.dk", CreateTime = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Utc)}
    );

    b.Entity<Role>().HasKey(r => r.RoleId);

    b.Entity<Role>().HasData(
        new Role { RoleId = 1, RoleName = "Admin" },
        new Role { RoleId = 2, RoleName = "Coordinator" },
        new Role { RoleId = 3, RoleName = "Requester" }
    );

    b.Entity<Role>().HasIndex(r => r.RoleName).IsUnique();

    b.Entity<UserRole>(e =>
    {
        e.HasKey(x => new { x.UserId, x.RoleId });    // composite primary key

        e.HasOne(x => x.User)
         .WithMany(u => u.UserRoles)
         .HasForeignKey(x => x.UserId)
         .OnDelete(DeleteBehavior.Cascade);           // deleting a user removes their links

        e.HasOne(x => x.Role)
         .WithMany(r => r.UserRoles)
         .HasForeignKey(x => x.RoleId)
         .OnDelete(DeleteBehavior.Restrict);          // a role in use can't be deleted

        e.HasData(
            new UserRole {UserId = 1, RoleId = 1} // 1 = admin user
        );
    });

    b.Entity<TranslationItem>(e =>
    {
        e.HasKey(x => x.ItemId);

        e.HasOne(x => x.User)
        .WithMany()
        .HasForeignKey(x => x.UserId)
        .OnDelete(DeleteBehavior.SetNull); // Skal en bruger der har items kunne slettes? Hvis ikke skal dette så ikke se anderledes ud?
    });

    b.Entity<TranslationTask>(e =>
    {
        e.HasKey(x => new {x.ItemId, x.UserId});

        e.HasOne(x => x.TranslationItem)
        .WithMany()
        .HasForeignKey(x => x.ItemId)
        .OnDelete(DeleteBehavior.Cascade);

        e.HasOne(x => x.User)
        .WithMany()
        .HasForeignKey(x => x.UserId)
        .OnDelete(DeleteBehavior.Cascade);

        e.Property(t => t.Status).HasConversion<string>(); // Converts status to string. 
    });

    b.Entity<WeeklyQuota>().HasKey(x => x.WeekStart); // WeekStart er datoen for ugens mandag (primary key)
    b.Entity<QuotaSetting>().HasData(new QuotaSetting { QuotaSettingId = 1, DefaultMaxWords = 10000 }); // Kvoten for den uge, hvis der ikke er en WeeklyQuota for ugen - standardværdi
    }
}