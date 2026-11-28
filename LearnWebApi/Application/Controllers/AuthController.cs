using Core.Auth;
using Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Persistence.DatabaseContext;
using Persistence.Dtos;
using Persistence.Dtos.Auth;

namespace Application.Controllers;

[Authorize]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [HttpPost("Register")]
    public async Task<IActionResult> Register(RegisterDto model)
    {
        var result = await _authService.RegisterAsync(model);
        if (result.IsAuthenticated) return Ok(result);

        return result.IsDuplicate
            ? Problem(statusCode: StatusCodes.Status409Conflict, detail: result.Message)
            : Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.Message);
    }

    [Authorize(Roles = ApplicationDBContext.AdminRole)]
    [HttpPost("AddRoleToUser")]
    public async Task<IActionResult> AddRoleToUser(AddRoleToUserDto model)
    {
        var error = await _authService.AddRoleToUserAsync(model);
        if (!string.IsNullOrEmpty(error))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: error);

        return Ok(new MainResponse { IsSuccess = true, Content = "Role ditambahkan" });
    }

    [Authorize(Roles = ApplicationDBContext.AdminRole)]
    [HttpPost("CreateRole")]
    public async Task<IActionResult> CreateRole(CreateRoleDTO model)
    {
        var response = await _authService.CreateRole(model);
        if (!response.Succeeded)
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                detail: string.Join(", ", response.Errors.Select(e => e.Description)));

        return Ok(new MainResponse { IsSuccess = true, Content = model.RoleName });
    }

    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [HttpPost("Login")]
    public async Task<IActionResult> Login(LoginDTO model, CancellationToken ct)
    {
        var result = await _authService.Login(model, ct);
        if (!result.Success) return Unauthorized();

        return Ok(new MainResponse { Content = result, IsSuccess = true, ErrorMessage = "" });
    }

    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [HttpPost("RefreshToken")]
    public async Task<IActionResult> RefreshToken(RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await _authService.RefreshToken(request, ct);
        if (!result.Success) return Unauthorized();

        return Ok(new MainResponse { IsSuccess = true, Content = result });
    }

    [HttpPost("Logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var userId = User.FindFirst(JwtTokenFactory.SubClaim)?.Value;
        if (userId is null) return Unauthorized();

        await _authService.Logout(userId, ct);
        return NoContent();
    }
}
