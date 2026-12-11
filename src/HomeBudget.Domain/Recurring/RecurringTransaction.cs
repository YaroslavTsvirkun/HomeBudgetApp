using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Domain.Recurring;

/// <summary>
/// Template of a regular income or expense (salary, rent, subscriptions). Generates real transactions
/// for every due occurrence; each generated transaction remembers its template.
/// </summary>
public sealed class RecurringTransaction : AuditableEntity<RecurringTransactionId>, IHouseholdScoped
{
    public const int CounterpartyMaxLength = 128;

    /// <summary>Safety limit: one run never creates more transactions than this per template.</summary>
    public const int MaxOccurrencesPerRun = 400;

    /// <summary>EF Core materialization (complex types cannot be bound through constructors).</summary>
    private RecurringTransaction()
        : base(default)
    {
        Amount = null!;
        Schedule = null!;
    }

    private RecurringTransaction(
        RecurringTransactionId id,
        HouseholdId householdId,
        Category category,
        Money amount,
        RecurrenceSchedule schedule,
        UserId ownerId)
        : base(id)
    {
        HouseholdId = householdId;
        CategoryId = category.Id;
        Kind = category.Kind;
        Amount = amount;
        Schedule = schedule;
        OwnerId = ownerId;
        NextOccurrenceOn = schedule.StartsOn;
    }

    public HouseholdId HouseholdId { get; private init; }

    public CategoryId CategoryId { get; private set; }

    public CategoryKind Kind { get; private init; }

    public Money Amount { get; private set; }

    public RecurrenceSchedule Schedule { get; private set; }

    /// <summary>Date of the next transaction to generate.</summary>
    public DateOnly NextOccurrenceOn { get; private set; }

    /// <summary>How many occurrences were generated or skipped.</summary>
    public int OccurrenceCount { get; private set; }

    /// <summary>Encrypted at rest.</summary>
    public string? Note { get; private set; }

    /// <summary>Income source or expense payee. Encrypted at rest.</summary>
    public string? Counterparty { get; private set; }

    /// <summary>Only for expenses.</summary>
    public PaymentMethod? PaymentMethod { get; private set; }

    /// <summary>The user recorded as the author of generated transactions.</summary>
    public UserId OwnerId { get; private init; }

    public bool IsPaused { get; private set; }

    public bool IsCompleted => !Schedule.Covers(NextOccurrenceOn);

    public static RecurringTransaction Create(
        HouseholdId householdId,
        Category category,
        Money amount,
        RecurrenceSchedule schedule,
        UserId ownerId,
        string? note = null,
        string? counterparty = null,
        PaymentMethod? paymentMethod = null)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(amount);
        ArgumentNullException.ThrowIfNull(schedule);
        category.EnsureAcceptsTransactions(householdId, category.Kind);

        var template = new RecurringTransaction(RecurringTransactionId.New(), householdId, category, amount, schedule, ownerId);
        template.ChangeDetails(note, counterparty, paymentMethod);
        return template;
    }

    public void ChangeAmount(Money amount) => Amount = amount ?? throw new ArgumentNullException(nameof(amount));

    public void ChangeCategory(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        category.EnsureAcceptsTransactions(HouseholdId, Kind);
        CategoryId = category.Id;
    }

    public void ChangeDetails(string? note, string? counterparty, PaymentMethod? paymentMethod)
    {
        Note = Guard.Optional(note, Transaction.NoteMaxLength, "recurring.note.invalid", "Note");
        Counterparty = Guard.Optional(counterparty, CounterpartyMaxLength, "recurring.counterparty.invalid", "Counterparty");
        PaymentMethod = Kind switch
        {
            CategoryKind.Expense when paymentMethod is { } method && !Enum.IsDefined(method) =>
                throw new DomainException("expense.payment_method.invalid", "Unknown payment method."),
            CategoryKind.Expense => paymentMethod ?? Transactions.PaymentMethod.Other,
            _ => null,
        };
    }

    public void Pause() => IsPaused = true;

    /// <summary>
    /// Resumes generation. Occurrences missed while paused are skipped, not back-filled:
    /// a paused subscription must not suddenly produce a pile of past payments.
    /// </summary>
    public void Resume(DateOnly today)
    {
        IsPaused = false;
        while (!IsCompleted && NextOccurrenceOn < today)
        {
            Advance();
        }
    }

    /// <summary>Creates the transactions for every occurrence due on or before <paramref name="today"/>.</summary>
    /// <param name="category">The template's category (loaded by the caller).</param>
    public IReadOnlyList<Transaction> GenerateDue(Category category, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(category);
        if (category.Id != CategoryId)
        {
            throw new DomainException("recurring.category.mismatch", "Category does not match the template.");
        }

        var generated = new List<Transaction>();
        while (!IsPaused && !IsCompleted && NextOccurrenceOn <= today && generated.Count < MaxOccurrencesPerRun)
        {
            var transaction = CreateTransaction(category, NextOccurrenceOn);
            transaction.LinkTo(Id);
            generated.Add(transaction);
            Advance();
        }

        return generated;
    }

    public bool IsDue(DateOnly today) => !IsPaused && !IsCompleted && NextOccurrenceOn <= today;

    /// <summary>Average amount per month (e.g. a yearly 1200 payment costs 100 a month).</summary>
    public decimal MonthlyEquivalent => decimal.Round(Amount.Amount * Schedule.OccurrencesPerMonth, Money.Scale, MidpointRounding.AwayFromZero);

    /// <summary>Members manage their own templates; owners manage all of them.</summary>
    public bool CanBeManagedBy(UserId userId, bool isHouseholdOwner) => isHouseholdOwner || OwnerId == userId;


    private Transaction CreateTransaction(Category category, DateOnly occurredOn) => Kind switch
    {
        CategoryKind.Income => Income.Record(HouseholdId, category, Amount, occurredOn, OwnerId, Note, Counterparty),
        _ => Expense.Record(HouseholdId, category, Amount, occurredOn, OwnerId, PaymentMethod ?? Transactions.PaymentMethod.Other, Note, Counterparty),
    };

    private void Advance()
    {
        OccurrenceCount++;
        NextOccurrenceOn = Schedule.OccurrenceAt(OccurrenceCount);
    }
}
