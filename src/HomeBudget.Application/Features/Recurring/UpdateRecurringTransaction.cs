using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Changes future occurrences; already generated transactions stay as they are.</summary>
public static class UpdateRecurringTransaction
{
    public sealed record Command(
        HouseholdId HouseholdId,
        RecurringTransactionId RecurringTransactionId,
        CategoryId CategoryId,
        decimal Amount,
        string Currency,
        string? Note,
        string? Counterparty,
        PaymentMethod? PaymentMethod);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Positive(command.Amount, "money.amount.invalid", "Amount")
            .Must(decimal.Round(command.Amount, Money.Scale) == command.Amount, "money.amount.precision", $"Amount must have at most {Money.Scale} decimal places.")
            .Currency(command.Currency, "currency.invalid")
            .MaxLength(command.Note, Transaction.NoteMaxLength, "recurring.note.invalid", "Note")
            .MaxLength(command.Counterparty, RecurringTransaction.CounterpartyMaxLength, "recurring.counterparty.invalid", "Counterparty")
            .Must(command.PaymentMethod is null || Enum.IsDefined(command.PaymentMethod.Value), "expense.payment_method.invalid", "Payment method has an unknown value.");
    }

    internal sealed class Handler(RecurringAccess access, ICategoryRepository categories) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var found = await access.AuthorizeAsync(command.HouseholdId, command.RecurringTransactionId, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            var template = found.Value;
            if (template.CategoryId != command.CategoryId)
            {
                var category = await categories.FindInHouseholdAsync(command.HouseholdId, command.CategoryId, cancellationToken);
                if (!category.IsSuccess)
                {
                    return category.Failure!;
                }

                template.ChangeCategory(category.Value);
            }

            template.ChangeAmount(Money.Create(command.Amount, command.Currency));
            template.ChangeDetails(command.Note, command.Counterparty, command.PaymentMethod);
            return Unit.Value;
        }
    }
}
