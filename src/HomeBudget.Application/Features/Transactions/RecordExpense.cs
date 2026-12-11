using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Application.Features.Budgets;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>Records an expense and reports the effect on the category's monthly budget, if one is set.</summary>
public static class RecordExpense
{
    public sealed record Command(
        HouseholdId HouseholdId, CategoryId CategoryId, decimal Amount, string? Currency, DateOnly OccurredOn,
        PaymentMethod PaymentMethod, string? Note, string? Payee);

    /// <param name="BudgetAlert">Present when the expense brings the category budget to its alert threshold or over the limit.</param>
    public sealed record Response(Guid Id, BudgetAlert? BudgetAlert);

    internal sealed class Validator(TimeProvider timeProvider) : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Transaction(command.Amount, command.Currency, command.OccurredOn, command.Note, timeProvider.Today())
            .Defined(command.PaymentMethod, "expense.payment_method.invalid", "Payment method")
            .MaxLength(command.Payee, Expense.PayeeMaxLength, "expense.payee.invalid", "Payee");
    }

    internal sealed class Handler(
        IHouseholdAccess access,
        ICategoryRepository categories,
        ITransactionRepository transactions,
        IBudgetAlertService budgetAlerts) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Write, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var category = await categories.FindInHouseholdAsync(command.HouseholdId, command.CategoryId, cancellationToken);
            if (!category.IsSuccess)
            {
                return category.Failure!;
            }

            var household = context.Value.Household;

            var expense = Expense.Record(
                household.Id,
                category.Value,
                Money.Create(command.Amount, command.Currency ?? household.BaseCurrency),
                command.OccurredOn,
                context.Value.UserId,
                command.PaymentMethod,
                command.Note,
                command.Payee);

            transactions.Add(expense);
            var alert = await budgetAlerts.CheckAsync(expense, cancellationToken);
            return new Response(expense.Id.Value, alert);
        }
    }
}
