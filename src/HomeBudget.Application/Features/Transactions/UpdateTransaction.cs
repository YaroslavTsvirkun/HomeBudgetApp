using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

public static class UpdateTransaction
{
    public sealed record Command(
        HouseholdId HouseholdId, TransactionId TransactionId, CategoryId CategoryId, decimal Amount, string Currency,
        DateOnly OccurredOn, string? Note, string? Counterparty, PaymentMethod? PaymentMethod);

    internal sealed class Validator(TimeProvider timeProvider) : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Transaction(command.Amount, command.Currency, command.OccurredOn, command.Note, timeProvider.Today())
            .Currency(command.Currency, "currency.invalid")
            .MaxLength(command.Counterparty, Expense.PayeeMaxLength, "transaction.counterparty.invalid", "Source / payee")
            .Must(command.PaymentMethod is null || Enum.IsDefined(command.PaymentMethod.Value), "expense.payment_method.invalid", "Payment method has an unknown value.");
    }

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories, ITransactionRepository transactions)
        : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Write, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var found = await transactions.FindInHouseholdAsync(command.HouseholdId, command.TransactionId, includeDeleted: false, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            var transaction = found.Value;
            if (transaction.CategoryId != command.CategoryId)
            {
                var category = await categories.FindInHouseholdAsync(command.HouseholdId, command.CategoryId, cancellationToken);
                if (!category.IsSuccess)
                {
                    return category.Failure!;
                }

                transaction.ChangeCategory(category.Value);
            }

            transaction.ChangeAmount(Money.Create(command.Amount, command.Currency));
            transaction.ChangeDate(command.OccurredOn);
            transaction.ChangeNote(command.Note);

            switch (transaction)
            {
                case Income income:
                    income.ChangeSource(command.Counterparty);
                    break;
                case Expense expense:
                    expense.ChangePayment(command.Counterparty, command.PaymentMethod ?? expense.PaymentMethod);
                    break;
            }

            return Unit.Value;
        }
    }
}
