using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Persistence.Models;

namespace Persistence.DatabaseContext;

public class ApplicationDBContext : IdentityDbContext<User>
{
    public const string AdminRole = "Admin";
    public const string UsersRole = "Users";
    public const string AdminRoleId = "7d0c3f0e-6a52-4a3c-9d3a-1f6f0e2b8a01";
    public const string UsersRoleId = "b1e7a2d4-3c5f-4e8a-9b6d-2a4c6e8f0b02";

    public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = AdminRoleId, Name = AdminRole, NormalizedName = "ADMIN", ConcurrencyStamp = AdminRoleId },
            new IdentityRole { Id = UsersRoleId, Name = UsersRole, NormalizedName = "USERS", ConcurrencyStamp = UsersRoleId });
    }
}
