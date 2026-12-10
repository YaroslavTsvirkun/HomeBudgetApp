using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;

namespace HomeBudget.Domain.Transactions;

/// <summary>
/// Positive monetary amount in a specific currency.
/// </summary>
public sealed record Money
{
    public const int Precision = 18;
    public const int Scale = 2;

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private init; }

    public string Currency { get; private init; }

    public static Money Create(decimal amount, string currency)
    {
        if (amount <= 0)
        {
            throw new DomainException("money.amount.invalid", "Amount must be greater than zero.");
        }

        if (decimal.Round(amount, Scale) != amount)
        {
            throw new DomainException("money.amount.precision", $"Amount must have at most {Scale} decimal places.");
        }

        return new Money(amount, Households.Currency.Normalize(currency));
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
