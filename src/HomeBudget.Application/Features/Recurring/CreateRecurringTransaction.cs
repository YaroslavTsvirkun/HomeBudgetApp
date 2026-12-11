using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Application.Features.Transactions;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Creates a template of a regular income or expense; its kind follows the category.</summary>
public static class CreateRecurringTransaction
{
    /// <summary>Back-filling past occurrences is limited to one year.</summary>
    public const int MaxBackfillMonths = 12;

    public sealed record Command(
        HouseholdId HouseholdId,
        CategoryId CategoryId,
        decimal Amount,
        string? Currency,
        RecurrenceFrequency Frequency,
        int Interval,
        DateOnly StartsOn,
        DateOnly? EndsOn,
        string? Note,
        string? Counterparty,
        PaymentMethod? PaymentMethod);

    internal sealed class Validator(TimeProvider timeProvider) : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Positive(command.Amount, "money.amount.invalid", "Amount")
            .Must(decimal.Round(command.Amount, Money.Scale) == command.Amount, "money.amount.precision", $"Amount must have at most {Money.Scale} decimal places.")
            .Currency(command.Currency, "currency.invalid", optional: true)
            .Defined(command.Frequency, "recurrence.frequency.invalid", "Frequency")
            .Range(command.Interval, 1, RecurrenceSchedule.MaxInterval, "recurrence.interval.invalid", "Interval")
            .Period(command.StartsOn, command.EndsOn, "recurrence.end.invalid")
            .Must(command.StartsOn >= timeProvider.Today().AddMonths(-MaxBackfillMonths), "recurrence.start.invalid",
                $"Start date must not be more than {MaxBackfillMonths} months in the past.")
            .MaxLength(command.Note, Transaction.NoteMaxLength, "recurring.note.invalid", "Note")
            .MaxLength(command.Counterparty, RecurringTransaction.CounterpartyMaxLength, "recurring.counterparty.invalid", "Counterparty")
            .Must(command.PaymentMethod is null || Enum.IsDefined(command.PaymentMethod.Value), "expense.payment_method.invalid", "Payment method has an unknown value.");
    }

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories, IRecurringTransactionRepository templates)
        : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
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

            var template = RecurringTransaction.Create(
                command.HouseholdId,
                category.Value,
                Money.Create(command.Amount, command.Currency ?? context.Value.Household.BaseCurrency),
                RecurrenceSchedule.Create(command.Frequency, command.Interval, command.StartsOn, command.EndsOn),
                context.Value.UserId,
                command.Note,
                command.Counterparty,
                command.PaymentMethod);

            templates.Add(template);
            return template.Id.Value;
        }
    }
}
