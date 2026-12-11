using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Budgets;

public static class UpdateBudget
{
    public sealed record Command(HouseholdId HouseholdId, BudgetId BudgetId, decimal Limit, string Currency, int AlertThresholdPercent);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Positive(command.Limit, "budget.limit.invalid", "Limit")
            .Must(decimal.Round(command.Limit, Money.Scale) == command.Limit, "money.amount.precision", $"Limit must have at most {Money.Scale} decimal places.")
            .Currency(command.Currency, "currency.invalid")
            .Range(command.AlertThresholdPercent, Budget.MinAlertThresholdPercent, Budget.MaxAlertThresholdPercent, "budget.threshold.invalid", "Alert threshold");
    }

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

            budget.Value.ChangeLimit(Money.Create(command.Limit, command.Currency));
            budget.Value.ChangeAlertThreshold(command.AlertThresholdPercent);
            return Unit.Value;
        }
    }
}
