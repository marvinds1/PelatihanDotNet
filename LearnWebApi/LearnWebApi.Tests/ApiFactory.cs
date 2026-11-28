using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Persistence.DatabaseContext;

namespace LearnWebApi.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin#Pass123";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "learnwebapi-tests-" + Guid.NewGuid().ToString("N"));

    private string AppDb => $"Data Source={Path.Combine(_dir, "app.db")}";
    private string TableDb => $"Data Source={Path.Combine(_dir, "table.db")}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", "Server=unused;Database=unused;User=unused;Password=unused");
        builder.UseSetting("ConnectionStrings:Redis", "");
        builder.UseSetting("JWT_Conf:Key", "test-only-signing-key-0123456789abcdef0123456789");
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("RateLimiting:AuthPermitPerMinute", "100000");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDBContext>>();
            services.RemoveAll<DbContextOptions<TableContext>>();
            services.AddDbContext<ApplicationDBContext>(o => o.UseSqlite(AppDb));
            services.AddDbContext<TableContext>(o => o.UseSqlite(TableDb));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        Directory.CreateDirectory(_dir);
        using (var app = new ApplicationDBContext(new DbContextOptionsBuilder<ApplicationDBContext>().UseSqlite(AppDb).Options))
            app.Database.EnsureCreated();
        using (var table = new TableContext(new DbContextOptionsBuilder<TableContext>().UseSqlite(TableDb).Options))
            table.Database.EnsureCreated();

        return base.CreateHost(builder);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }
}
