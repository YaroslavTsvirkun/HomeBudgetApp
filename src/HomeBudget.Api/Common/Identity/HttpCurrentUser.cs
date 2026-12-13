using System.Security.Claims;
using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Api.Common.Identity;

/// <summary>
/// Поточний користувач запиту: локальний ідентифікатор, який <see cref="LocalUserClaimsTransformation"/> додає до токена.
/// Claim <c>sub</c> навмисно не використовується: це ідентифікатор провайдера, а не користувача застосунку.
/// </summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public UserId? Id
    {
        get
        {
            var raw = accessor.HttpContext?.User.FindFirstValue(LocalUserClaimsTransformation.UserIdClaim);
            return Guid.TryParse(raw, out var id) ? UserId.From(id) : null;
        }
    }
}
