using Microsoft.EntityFrameworkCore;
using Gettinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore.Query.Internal;

namespace Gettinge_Translation_Planner.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder b)
    {   
    b.Entity<Role>().HasKey(r => r.RoleId);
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
    });
    }
}