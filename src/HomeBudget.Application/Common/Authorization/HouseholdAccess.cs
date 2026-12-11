using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Common.Authorization;

/// <summary>Minimal role a use case requires (roles are hierarchical: Viewer ⊂ Member ⊂ Owner).</summary>
public enum HouseholdAccessLevel
{
    Read,
    Write,
    Manage,
}

/// <summary>Write-side guard: loads the household aggregate and checks the caller's role.</summary>
public interface IHouseholdAccess
{
    Task<Result<HouseholdContext>> AuthorizeAsync(HouseholdId householdId, HouseholdAccessLevel level, CancellationToken cancellationToken);
}

/// <summary>Read-side guard: cheap membership check without loading aggregates.</summary>
public interface IHouseholdReadAccess
{
    Task<Result<UserId>> AuthorizeAsync(HouseholdId householdId, CancellationToken cancellationToken);
}

public sealed record HouseholdContext(Household Household, UserId UserId);

internal sealed class HouseholdAccess(IHouseholdRepository households, ICurrentUser currentUser) : IHouseholdAccess
{
    public async Task<Result<HouseholdContext>> AuthorizeAsync(
        HouseholdId householdId, HouseholdAccessLevel level, CancellationToken cancellationToken)
    {
        if (currentUser.Id is not { } userId)
        {
            return Failure.Unauthorized();
        }

        var household = await households.FindAsync(householdId, cancellationToken);
        if (household is null || !household.CanRead(userId))
        {
            // Do not reveal the existence of households the caller does not belong to.
            return HouseholdFailures.NotFound;
        }

        var allowed = level switch
        {
            HouseholdAccessLevel.Read => true,
            HouseholdAccessLevel.Write => household.CanWrite(userId),
            HouseholdAccessLevel.Manage => household.CanManage(userId),
            _ => false,
        };

        return allowed ? new HouseholdContext(household, userId) : Failure.Forbidden();
    }
}

internal sealed class HouseholdReadAccess(IBudgetReadStore store, ICurrentUser currentUser) : IHouseholdReadAccess
{
    public async Task<Result<UserId>> AuthorizeAsync(HouseholdId householdId, CancellationToken cancellationToken)
    {
        if (currentUser.Id is not { } userId)
        {
            return Failure.Unauthorized();
        }

        var isMember = await store.HouseholdMembers.AnyAsync(m => m.HouseholdId == householdId && m.UserId == userId, cancellationToken);
        return isMember ? userId : HouseholdFailures.NotFound;
    }
}

internal static class HouseholdFailures
{
    public static readonly Failure NotFound = Failure.NotFound("household.not_found", "Household not found.");
}
