using System.Globalization;
using System.Security.Claims;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;

namespace HomeBudget.Api.Common.Identity;

/// <summary>
/// Зіставляє обліковий запис провайдера з локальним користувачем і додає до принципала claim з його ідентифікатором.
/// Перший запит нового користувача створює локальний запис; далі відповідність кешується, щоб не звертатися до бази щоразу.
/// </summary>
internal sealed partial class LocalUserClaimsTransformation(
    ICommandHandler<SignInExternalUser.Command, Guid> signIn,
    IMemoryCache cache,
    ILogger<LocalUserClaimsTransformation> logger) : IClaimsTransformation
{
    public const string UserIdClaim = "homebudget:user_id";

    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        var subject = principal.FindFirstValue("sub");
        if (subject is null || principal.HasClaim(c => c.Type == UserIdClaim))
        {
            return principal;
        }

        var cacheKey = "user-by-subject:" + subject;
        if (!cache.TryGetValue(cacheKey, out Guid userId))
        {
            var command = new SignInExternalUser.Command(
                subject,
                principal.FindFirstValue("email"),
                string.Equals(principal.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase),
                principal.FindFirstValue("name") ?? principal.FindFirstValue("preferred_username"));
            var result = await signIn.HandleAsync(command, CancellationToken.None);
            if (!result.IsSuccess)
            {
                // Без локального користувача claim не додається, і сценарії відповідають 401.
                LogSignInRejected(logger, subject, result.Failure!.Code);
                return principal;
            }

            userId = result.Value;
            cache.Set(cacheKey, userId, CacheDuration);
        }

        // Принципал не змінюємо на місці: трансформація може викликатися повторно для того самого запиту.
        var transformed = principal.Clone();
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(UserIdClaim, userId.ToString("D", CultureInfo.InvariantCulture)));
        transformed.AddIdentity(identity);
        return transformed;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in of external subject {Subject} was rejected: {Code}")]
    private static partial void LogSignInRejected(ILogger logger, string subject, string code);
}
