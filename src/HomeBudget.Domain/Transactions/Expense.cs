using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Domain.Transactions;

public sealed class Expense : Transaction
{
    public const int PayeeMaxLength = 128;

    private Expense()
    {
    }

    private Expense(
        TransactionId id,
        HouseholdId householdId,
        CategoryId categoryId,
        Money amount,
        DateOnly occurredOn,
        string? note,
        UserId recordedById,
        string? payee,
        PaymentMethod paymentMethod)
        : base(id, householdId, categoryId, amount, occurredOn, note, recordedById)
    {
        Payee = payee;
        PaymentMethod = paymentMethod;
    }

    /// <summary>Who received the money (shop, service provider, …).</summary>
    public string? Payee { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; }

    public override CategoryKind CategoryKind => CategoryKind.Expense;

    public static Expense Record(
        HouseholdId householdId,
        Category category,
        Money amount,
        DateOnly occurredOn,
        UserId recordedBy,
        PaymentMethod paymentMethod,
        string? note = null,
        string? payee = null)
    {
        ArgumentNullException.ThrowIfNull(amount);
        Accept(category, householdId, CategoryKind.Expense);
        return new Expense(
            TransactionId.New(), householdId, category.Id, amount, occurredOn,
            NormalizeNote(note), recordedBy, NormalizePayee(payee), ValidateMethod(paymentMethod));
    }

    public void ChangePayment(string? payee, PaymentMethod paymentMethod)
    {
        EnsureNotDeleted();
        Payee = NormalizePayee(payee);
        PaymentMethod = ValidateMethod(paymentMethod);
    }

    private static string? NormalizePayee(string? payee) =>
        Guard.Optional(payee, PayeeMaxLength, "expense.payee.invalid", "Payee");

    private static PaymentMethod ValidateMethod(PaymentMethod method) =>
        Enum.IsDefined(method) ? method : throw new DomainException("expense.payment_method.invalid", "Unknown payment method.");
}
