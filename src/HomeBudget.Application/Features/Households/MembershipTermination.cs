using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;

namespace HomeBudget.Application.Features.Households;

/// <summary>
/// Shared rule for removing and leaving: the member's recurring templates in this household are paused,
/// so no new transactions are recorded in the name of someone who no longer has access.
/// </summary>
internal sealed class MembershipTermination(IRecurringTransactionRepository templates)
{
    public async Task<int> TerminateAsync(Household household, UserId userId, CancellationToken cancellationToken)
    {
        household.RemoveMember(userId);

        var owned = await templates.ListByOwnerAsync(household.Id, userId, cancellationToken);
        foreach (var template in owned.Where(t => !t.IsPaused))
        {
            template.Pause();
        }

        return owned.Count;
    }
}
