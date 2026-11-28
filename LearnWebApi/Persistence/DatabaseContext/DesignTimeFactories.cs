using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Persistence.DatabaseContext;

internal static class DesignTimeConnection
{
    public static string Value =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Database")
        ?? "Server=localhost;Database=learnwebapi;User=design;Password=design";
}

public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDBContext>
{
    public ApplicationDBContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ApplicationDBContext>()
            .UseMySql(DesignTimeConnection.Value, PersistenceRegistration.DefaultServerVersion).Options);
}

public class TableContextFactory : IDesignTimeDbContextFactory<TableContext>
{
    public TableContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TableContext>()
            .UseMySql(DesignTimeConnection.Value, PersistenceRegistration.DefaultServerVersion).Options);
}
