using System.Security.Claims;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Application.Abstractions.Identity;

namespace HomeBudget.Api.Common.Identity;

/// <summary>Resolves the acting user from the authenticated principal (<c>sub</c> / name identifier claim).</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public UserId? Id
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            var raw = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? UserId.From(id) : null;
        }
    }
}
