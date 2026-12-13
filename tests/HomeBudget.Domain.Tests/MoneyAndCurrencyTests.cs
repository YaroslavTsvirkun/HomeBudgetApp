using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Domain.Tests;

public sealed class MoneyAndCurrencyTests
{
    [Theory]
    [InlineData("uah", "UAH")]
    [InlineData(" eur ", "EUR")]
    [InlineData("Usd", "USD")]
    public void CurrencyIsNormalizedToUpperCase(string code, string expected) =>
        Assert.Equal(expected, Currency.Normalize(code));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UA")]
    [InlineData("UAHH")]
    [InlineData("U4H")]
    [InlineData("ГРН")]
    public void CurrencyMustBeThreeLatinLetters(string? code)
    {
        var error = Assert.Throws<DomainException>(() => Currency.Normalize(code));

        Assert.Equal("currency.invalid", error.Code);
    }

    [Fact]
    public void MoneyKeepsAmountAndNormalizedCurrency()
    {
        var money = Money.Create(1250.5m, "uah");

        Assert.Equal(1250.5m, money.Amount);
        Assert.Equal("UAH", money.Currency);
        Assert.Equal(Money.Create(1250.50m, "UAH"), money);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AmountMustBePositive(decimal amount)
    {
        var error = Assert.Throws<DomainException>(() => Money.Create(amount, "UAH"));

        Assert.Equal("money.amount.invalid", error.Code);
    }

    [Fact]
    public void AmountHasAtMostTwoDecimalPlaces()
    {
        var error = Assert.Throws<DomainException>(() => Money.Create(10.005m, "UAH"));

        Assert.Equal("money.amount.precision", error.Code);
    }
}
