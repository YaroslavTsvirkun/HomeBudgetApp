using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Recurring;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Loads a template the caller may manage: Members their own ones, Owners every template of the household.</summary>
internal sealed class RecurringAccess(IHouseholdAccess access, IRecurringTransactionRepository templates)
{
    public async Task<Result<RecurringTransaction>> AuthorizeAsync(
        HouseholdId householdId, RecurringTransactionId id, CancellationToken cancellationToken)
    {
        var context = await access.AuthorizeAsync(householdId, HouseholdAccessLevel.Write, cancellationToken);
        if (!context.IsSuccess)
        {
            return context.Failure!;
        }

        var template = await templates.FindInHouseholdAsync(householdId, id, cancellationToken);
        if (!template.IsSuccess)
        {
            return template.Failure!;
        }

        var userId = context.Value.UserId;
        return template.Value.CanBeManagedBy(userId, context.Value.Household.CanManage(userId))
            ? template
            : Failure.Forbidden("Only the author or a household owner can manage this recurring transaction.");
    }
}
