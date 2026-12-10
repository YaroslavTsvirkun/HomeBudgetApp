using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Domain.Transactions;

public sealed class Income : Transaction
{
    public const int SourceMaxLength = 128;

    private Income()
    {
    }

    private Income(
        TransactionId id,
        HouseholdId householdId,
        CategoryId categoryId,
        Money amount,
        DateOnly occurredOn,
        string? note,
        UserId recordedById,
        string? source)
        : base(id, householdId, categoryId, amount, occurredOn, note, recordedById)
    {
        Source = source;
    }

    /// <summary>Where the money came from (employer, client, …).</summary>
    public string? Source { get; private set; }

    public override CategoryKind CategoryKind => CategoryKind.Income;

    public static Income Record(
        HouseholdId householdId,
        Category category,
        Money amount,
        DateOnly occurredOn,
        UserId recordedBy,
        string? note = null,
        string? source = null)
    {
        ArgumentNullException.ThrowIfNull(amount);
        Accept(category, householdId, CategoryKind.Income);
        return new Income(
            TransactionId.New(), householdId, category.Id, amount, occurredOn,
            NormalizeNote(note), recordedBy, NormalizeSource(source));
    }

    public void ChangeSource(string? source)
    {
        EnsureNotDeleted();
        Source = NormalizeSource(source);
    }

    private static string? NormalizeSource(string? source) =>
        Guard.Optional(source, SourceMaxLength, "income.source.invalid", "Source");
}
