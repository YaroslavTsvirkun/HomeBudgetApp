using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Budgets;

/// <summary>Sets a monthly limit for an expense category (one budget per category).</summary>
public static class CreateBudget
{
    public sealed record Command(HouseholdId HouseholdId, CategoryId CategoryId, decimal Limit, string? Currency, int? AlertThresholdPercent);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Positive(command.Limit, "budget.limit.invalid", "Limit")
            .Must(decimal.Round(command.Limit, Money.Scale) == command.Limit, "money.amount.precision", $"Limit must have at most {Money.Scale} decimal places.")
            .Currency(command.Currency, "currency.invalid", optional: true)
            .Range(command.AlertThresholdPercent ?? Budget.DefaultAlertThresholdPercent,
                Budget.MinAlertThresholdPercent, Budget.MaxAlertThresholdPercent, "budget.threshold.invalid", "Alert threshold");
    }

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories, IBudgetRepository budgets)
        : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var category = await categories.FindInHouseholdAsync(command.HouseholdId, command.CategoryId, cancellationToken);
            if (!category.IsSuccess)
            {
                return category.Failure!;
            }

            if (await budgets.ExistsForCategoryAsync(command.HouseholdId, command.CategoryId, cancellationToken))
            {
                return Failure.Conflict("budget.duplicate", "This category already has a budget; change it instead.");
            }

            var budget = Budget.Create(
                command.HouseholdId,
                category.Value,
                Money.Create(command.Limit, command.Currency ?? context.Value.Household.BaseCurrency),
                command.AlertThresholdPercent ?? Budget.DefaultAlertThresholdPercent);
            budgets.Add(budget);
            return budget.Id.Value;
        }
    }
}
