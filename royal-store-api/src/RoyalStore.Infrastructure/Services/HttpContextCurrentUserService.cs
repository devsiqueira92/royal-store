using Microsoft.AspNetCore.Http;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Permissions;
using RoyalStore.Infrastructure.Authentication;
using System.Security.Claims;

namespace RoyalStore.Infrastructure.Services;

internal sealed class HttpContextCurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? CurrentUserId =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public Guid? SessionId =>
        SessionClaims.Read(_httpContextAccessor.HttpContext?.User);

    public bool HasPermission(Permission permission) =>
        _httpContextAccessor.HttpContext?.User?.HasClaim("permission", PermissionCatalog.NameOf(permission)) ?? false;
}
