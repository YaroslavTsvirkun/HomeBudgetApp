using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Infrastructure.Identity;

/// <summary>Fallback for background/system processes (no authenticated user).</summary>
internal sealed class SystemCurrentUser : ICurrentUser
{
    public UserId? Id => null;
}
