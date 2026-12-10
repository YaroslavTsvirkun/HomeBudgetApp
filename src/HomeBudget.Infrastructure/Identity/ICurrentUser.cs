using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Infrastructure.Identity;

/// <summary>The user on whose behalf the current operation runs.</summary>
public interface ICurrentUser
{
    /// <summary><c>null</c> for anonymous callers and system processes.</summary>
    UserId? Id { get; }
}

/// <summary>Fallback for background/system processes.</summary>
internal sealed class SystemCurrentUser : ICurrentUser
{
    public UserId? Id => null;
}
