using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Auth;
using ShipmentERP.Application.Common;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthAndAdminService _auth;
    private readonly ICurrentUserService _currentUser;

    public AuthController(AuthAndAdminService auth, ICurrentUserService currentUser)
    {
        _auth = auth;
        _currentUser = currentUser;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(request, ct));

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        _currentUser.UserId,
        _currentUser.Username,
        _currentUser.Role,
        _currentUser.Department,
        _currentUser.DepartmentId
    });
}
