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

public readonly record struct TransactionId(Guid Value) : IStronglyTypedId<TransactionId>
{
    public static TransactionId From(Guid value) => new(value);
    public static TransactionId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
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
