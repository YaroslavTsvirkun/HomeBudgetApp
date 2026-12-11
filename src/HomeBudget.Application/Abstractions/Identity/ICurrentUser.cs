using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Abstractions.Identity;

/// <summary>The user on whose behalf the current operation runs.</summary>
public interface ICurrentUser
{
    /// <summary><c>null</c> for anonymous callers and system processes.</summary>
    UserId? Id { get; }
}
