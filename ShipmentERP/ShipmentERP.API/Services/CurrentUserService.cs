using System.Security.Claims;
using ShipmentERP.Application.Common;

namespace ShipmentERP.API.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContext;

    public CurrentUserService(IHttpContextAccessor httpContext) => _httpContext = httpContext;

    private ClaimsPrincipal? User => _httpContext.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public int? UserId => int.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public string Username => User?.Identity?.Name ?? "system";

    public string Role => User?.FindFirstValue(ClaimTypes.Role) ?? "System";

    public string Department => User?.FindFirstValue("department") ?? "System";

    public int? DepartmentId => int.TryParse(User?.FindFirstValue("departmentId"), out var id) ? id : null;
}
