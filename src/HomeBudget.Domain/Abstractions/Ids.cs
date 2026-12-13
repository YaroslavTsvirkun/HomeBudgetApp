namespace HomeBudget.Domain.Abstractions;

public readonly record struct UserId(Guid Value) : IStronglyTypedId<UserId>
{
    public static UserId From(Guid value) => new(value);
    public static UserId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct HouseholdId(Guid Value) : IStronglyTypedId<HouseholdId>
{
    public static HouseholdId From(Guid value) => new(value);
    public static HouseholdId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct CategoryId(Guid Value) : IStronglyTypedId<CategoryId>
{
    public static CategoryId From(Guid value) => new(value);
    public static CategoryId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

/// <summary>
/// Ідентифікатор транзакції. Порівнюваний, бо слугує останнім ключем курсора в посторінковому списку:
/// у запиті до бази порівняння виконує PostgreSQL над стовпцем uuid.
/// </summary>
public readonly record struct TransactionId(Guid Value) : IStronglyTypedId<TransactionId>, IComparable<TransactionId>
{
    public static TransactionId From(Guid value) => new(value);
    public static TransactionId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();

    public int CompareTo(TransactionId other) => Value.CompareTo(other.Value);

    public static bool operator <(TransactionId left, TransactionId right) => left.CompareTo(right) < 0;

    public static bool operator >(TransactionId left, TransactionId right) => left.CompareTo(right) > 0;

    public static bool operator <=(TransactionId left, TransactionId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(TransactionId left, TransactionId right) => left.CompareTo(right) >= 0;
}

public readonly record struct AuditEntryId(Guid Value) : IStronglyTypedId<AuditEntryId>
{
    public static AuditEntryId From(Guid value) => new(value);
    public static AuditEntryId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct BudgetId(Guid Value) : IStronglyTypedId<BudgetId>
{
    public static BudgetId From(Guid value) => new(value);
    public static BudgetId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct RecurringTransactionId(Guid Value) : IStronglyTypedId<RecurringTransactionId>
{
    public static RecurringTransactionId From(Guid value) => new(value);
    public static RecurringTransactionId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}
