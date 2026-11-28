using Core.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence.DatabaseContext;
using Persistence.Dtos.Auth;
using Persistence.Models;
using Persistence.Repositories.RefreshToken;

namespace Core.Auth;

public interface IAuthService
{
    Task<AuthDto> RegisterAsync(RegisterDto model);
    Task<string> AddRoleToUserAsync(AddRoleToUserDto model);
    Task<IdentityResult> CreateRole(CreateRoleDTO model);
    Task<AuthenticationResponse> Login(LoginDTO model, CancellationToken ct = default);
    Task<AuthenticationResponse> RefreshToken(RefreshTokenRequest request, CancellationToken ct = default);
    Task Logout(string userId, CancellationToken ct = default);
}

public sealed class AuthService : IAuthService
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IRefreshTokenStore _refreshTokens;
    private readonly JwtTokenFactory _tokens;
    private readonly ISessionValidator _sessions;
    private readonly TimeProvider _time;

    public AuthService(UserManager<User> userManager, RoleManager<IdentityRole> roleManager, IRefreshTokenStore refreshTokens,
        JwtTokenFactory tokens, ISessionValidator sessions, TimeProvider time)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _refreshTokens = refreshTokens;
        _tokens = tokens;
        _sessions = sessions;
        _time = time;
    }

    public async Task<string> AddRoleToUserAsync(AddRoleToUserDto model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user is null || !await _roleManager.RoleExistsAsync(model.Role))
            return "Invalid user ID/Role";

        if (await _userManager.IsInRoleAsync(user, model.Role))
            return "User sudah didaftarkan pada role tersebut";

        var result = await _userManager.AddToRoleAsync(user, model.Role);
        return result.Succeeded ? string.Empty : "Gagal menambahkan role";
    }

    public Task<IdentityResult> CreateRole(CreateRoleDTO model) =>
        _roleManager.CreateAsync(new IdentityRole { Name = model.RoleName });

    public async Task<AuthenticationResponse> Login(LoginDTO model, CancellationToken ct = default)
    {
        var user = await _userManager.FindByNameAsync(model.Email);
        if (user is null) return new AuthenticationResponse();

        if (await _userManager.IsLockedOutAsync(user)) return new AuthenticationResponse();

        if (!await _userManager.CheckPasswordAsync(user, model.Password))
        {
            await _userManager.AccessFailedAsync(user);
            return new AuthenticationResponse();
        }

        if (await _userManager.GetAccessFailedCountAsync(user) > 0)
            await _userManager.ResetAccessFailedCountAsync(user);

        return await Issue(user, ct);
    }

    public async Task<AuthDto> RegisterAsync(RegisterDto model)
    {
        if (await _userManager.FindByEmailAsync(model.Email) is not null)
            return new AuthDto { Message = "Email sudah teregistrasi!", IsDuplicate = true };

        var user = new User { UserName = model.Email, Email = model.Email, Name = model.Name };

        IdentityResult result;
        try
        {
            result = await _userManager.CreateAsync(user, model.Password);
        }
        catch (DbUpdateException)
        {
            return new AuthDto { Message = "Email sudah teregistrasi!", IsDuplicate = true };
        }

        if (!result.Succeeded)
        {
            var duplicate = result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail");
            return new AuthDto
            {
                Message = string.Join(", ", result.Errors.Select(e => e.Description)),
                IsDuplicate = duplicate
            };
        }

        await _userManager.AddToRoleAsync(user, ApplicationDBContext.UsersRole);

        return new AuthDto
        {
            Email = user.Email,
            IsAuthenticated = true,
            Roles = new List<string> { ApplicationDBContext.UsersRole },
            Username = user.UserName
        };
    }

    public async Task<AuthenticationResponse> RefreshToken(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var identity = await _tokens.ValidateIgnoringLifetime(request.AccessToken);
        var userId = identity?.FindFirst(JwtTokenFactory.SubClaim)?.Value;
        var stamp = identity?.FindFirst(JwtTokenFactory.StampClaim)?.Value;
        if (userId is null || stamp is null) return new AuthenticationResponse();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || user.SecurityStamp != stamp) return new AuthenticationResponse();

        var newRefresh = JwtTokenFactory.NewRefreshToken();
        var now = _time.GetUtcNow().UtcDateTime;
        var outcome = await _refreshTokens.Rotate(userId, JwtTokenFactory.Hash(request.RefreshToken),
            JwtTokenFactory.Hash(newRefresh), now.Add(_tokens.RefreshTokenLifetime), now, ct);

        switch (outcome)
        {
            case RotateResult.Rotated:
                var roles = await _userManager.GetRolesAsync(user);
                return new AuthenticationResponse
                {
                    AccessToken = _tokens.CreateAccessToken(user, roles),
                    RefreshToken = newRefresh,
                    ExpiresIn = (int)_tokens.AccessTokenLifetime.TotalSeconds,
                    Success = true
                };
            case RotateResult.Reused:
                await RotateStamp(user, ct);
                return new AuthenticationResponse();
            default:
                return new AuthenticationResponse();
        }
    }

    public async Task Logout(string userId, CancellationToken ct = default)
    {
        await _refreshTokens.Revoke(userId, ct);
        var user = await _userManager.FindByIdAsync(userId);
        if (user is not null)
            await RotateStamp(user, ct);
    }

    private async Task RotateStamp(User user, CancellationToken ct)
    {
        await _userManager.UpdateSecurityStampAsync(user);
        if (user.SecurityStamp is not null)
            await _sessions.Store(user.Id, user.SecurityStamp, ct);
    }

    private async Task<AuthenticationResponse> Issue(User user, CancellationToken ct)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var refresh = JwtTokenFactory.NewRefreshToken();
        var now = _time.GetUtcNow().UtcDateTime;
        await _refreshTokens.Set(user.Id, JwtTokenFactory.Hash(refresh), now.Add(_tokens.RefreshTokenLifetime), ct);

        return new AuthenticationResponse
        {
            AccessToken = _tokens.CreateAccessToken(user, roles),
            RefreshToken = refresh,
            ExpiresIn = (int)_tokens.AccessTokenLifetime.TotalSeconds,
            Success = true
        };
    }
}
