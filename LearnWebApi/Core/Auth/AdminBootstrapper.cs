using Core.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Persistence.DatabaseContext;
using Persistence.Models;

namespace Core.Auth;

public sealed class AdminBootstrapper
{
    private readonly UserManager<User> _users;
    private readonly AdminOptions _options;
    private readonly ILogger<AdminBootstrapper> _logger;

    public AdminBootstrapper(UserManager<User> users, IOptions<AdminOptions> options, ILogger<AdminBootstrapper> logger)
    {
        _users = users;
        _options = options.Value;
        _logger = logger;
    }

    public async Task Run()
    {
        if (string.IsNullOrWhiteSpace(_options.Email))
        {
            _logger.LogInformation("Admin:Email not configured; skipping admin bootstrap");
            return;
        }

        var admin = await _users.FindByEmailAsync(_options.Email);
        if (admin is null)
        {
            if (string.IsNullOrWhiteSpace(_options.Password))
                throw new InvalidOperationException("Admin:Password is required to create the admin account.");

            admin = new User { UserName = _options.Email, Email = _options.Email, Name = _options.Name };
            var created = await _users.CreateAsync(admin, _options.Password);
            if (!created.Succeeded)
                throw new InvalidOperationException("Admin bootstrap failed: " + string.Join("; ", created.Errors.Select(e => e.Description)));
        }

        if (!await _users.IsInRoleAsync(admin, ApplicationDBContext.AdminRole))
            await _users.AddToRoleAsync(admin, ApplicationDBContext.AdminRole);
    }
}
