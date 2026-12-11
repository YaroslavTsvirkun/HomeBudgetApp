using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;

namespace HomeBudget.Application.Features.Budgets;

public static class DeleteBudget
{
    public sealed record Command(HouseholdId HouseholdId, BudgetId BudgetId);

    internal sealed class Handler(IHouseholdAccess access, IBudgetRepository budgets) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var budget = await budgets.FindInHouseholdAsync(command.HouseholdId, command.BudgetId, cancellationToken);
            if (!budget.IsSuccess)
            {
                return budget.Failure!;
            }

            budgets.Remove(budget.Value);
            return Unit.Value;
        }
    }
}
