using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Domain.Transactions;

/// <summary>
/// A money movement in a household budget. Concrete kinds are <see cref="Income"/> and <see cref="Expense"/>
/// (Template Method: each kind declares which category kind it accepts).
/// </summary>
public abstract class Transaction : AuditableEntity<TransactionId>, IHouseholdScoped, ISoftDeletable
{
    public const int NoteMaxLength = 500;

    /// <summary>EF Core materialization (complex types cannot be bound through constructors).</summary>
    protected Transaction()
        : base(default)
    {
        Amount = null!;
    }

    protected Transaction(
        TransactionId id,
        HouseholdId householdId,
        CategoryId categoryId,
        Money amount,
        DateOnly occurredOn,
        string? note,
        UserId recordedById)
        : base(id)
    {
        HouseholdId = householdId;
        CategoryId = categoryId;
        Amount = amount;
        OccurredOn = occurredOn;
        Note = note;
        RecordedById = recordedById;
    }

    public HouseholdId HouseholdId { get; private init; }

    public CategoryId CategoryId { get; private set; }

    public Money Amount { get; private set; }

    public DateOnly OccurredOn { get; private set; }

    /// <summary>Free-form note. Encrypted at rest.</summary>
    public string? Note { get; private set; }

    /// <summary>The user who recorded the transaction (business author, not the last editor).</summary>
    public UserId RecordedById { get; private init; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public UserId? DeletedById { get; private set; }

    /// <summary>The schedule that generated this transaction, if any.</summary>
    public RecurringTransactionId? RecurringTransactionId { get; private set; }

    /// <summary>Which category kind this transaction kind may reference.</summary>
    public abstract CategoryKind CategoryKind { get; }

    public void ChangeCategory(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        EnsureNotDeleted();
        category.EnsureAcceptsTransactions(HouseholdId, CategoryKind);
        CategoryId = category.Id;
    }

    public void ChangeAmount(Money amount)
    {
        EnsureNotDeleted();
        Amount = amount ?? throw new ArgumentNullException(nameof(amount));
    }

    public void ChangeDate(DateOnly occurredOn)
    {
        EnsureNotDeleted();
        OccurredOn = occurredOn;
    }

    public void ChangeNote(string? note)
    {
        EnsureNotDeleted();
        Note = NormalizeNote(note);
    }

    /// <summary>Brings back a deleted transaction (undo of a logical delete).</summary>
    public void Restore()
    {
        if (!IsDeleted)
        {
            throw new DomainException("transaction.not_deleted", "Transaction is not deleted.");
        }

        IsDeleted = false;
        DeletedAtUtc = null;
        DeletedById = null;
    }

    internal void LinkTo(RecurringTransactionId recurringTransactionId) => RecurringTransactionId = recurringTransactionId;

    void ISoftDeletable.MarkDeleted(
UserId? by, DateTimeOffset at)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAtUtc = at;
        DeletedById = by;
    }

    protected static string? NormalizeNote(string? note) =>
        Guard.Optional(note, NoteMaxLength, "transaction.note.invalid", "Note");

    protected static void Accept(Category category, HouseholdId householdId, CategoryKind kind)
    {
        ArgumentNullException.ThrowIfNull(category);
        category.EnsureAcceptsTransactions(householdId, kind);
    }

    protected void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new DomainException("transaction.deleted", "Transaction has been deleted.");
        }
    }
}
