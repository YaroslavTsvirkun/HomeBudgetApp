using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>Request rules shared by the transaction use cases.</summary>
internal static class TransactionRules
{
    /// <summary>Earliest accepted operation date (protects against typos such as year 0202).</summary>
    public static readonly DateOnly EarliestDate = new(2000, 1, 1);

    /// <summary>
    /// A transaction records a fact, so its date may not lie in the future. One day of tolerance covers
    /// users whose local date is ahead of UTC. Planned payments are modelled as recurring transactions.
    /// </summary>
    public const int FutureToleranceDays = 1;

    public static RuleSet Transaction(this RuleSet rules, decimal amount, string? currency, DateOnly occurredOn, string? note, DateOnly today) => rules
        .Positive(amount, "money.amount.invalid", "Amount")
        .Must(decimal.Round(amount, Money.Scale) == amount, "money.amount.precision", $"Amount must have at most {Money.Scale} decimal places.")
        .Currency(currency, "currency.invalid", optional: true)
        .Must(occurredOn >= EarliestDate, "transaction.date.invalid", $"Date must not be earlier than {EarliestDate:yyyy-MM-dd}.")
        .Must(occurredOn <= today.AddDays(FutureToleranceDays), "transaction.date.future", "Date must not be in the future; use a recurring transaction for planned payments.")
        .MaxLength(note, Domain.Transactions.Transaction.NoteMaxLength, "transaction.note.invalid", "Note");

    public static DateOnly Today(this TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
}
