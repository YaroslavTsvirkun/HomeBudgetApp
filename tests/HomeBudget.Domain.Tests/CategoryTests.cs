using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Domain.Tests;

public sealed class CategoryTests
{
    private readonly HouseholdId _household = HouseholdId.New();

    [Fact]
    public void NameIsTrimmedAndAppearanceNormalized()
    {
        var category = TestData.Expense(_household, "  Продукти  ");

        category.ChangeAppearance(" #2f6f5e ", "🛒");

        Assert.Equal("Продукти", category.Name);
        Assert.Equal("#2F6F5E", category.Color);
        Assert.Equal("🛒", category.Icon);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyNameIsRejected(string name)
    {
        var error = Assert.Throws<DomainException>(() => TestData.Expense(_household, name));

        Assert.Equal("category.name.invalid", error.Code);
    }

    [Fact]
    public void TooLongNameIsRejected()
    {
        var error = Assert.Throws<DomainException>(() => TestData.Expense(_household, new string('я', Category.NameMaxLength + 1)));

        Assert.Equal("category.name.invalid", error.Code);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    public void ColourMustBeHex(string color)
    {
        var category = TestData.Expense(_household);

        var error = Assert.Throws<DomainException>(() => category.ChangeAppearance(color, null));

        Assert.Equal("category.color.invalid", error.Code);
    }

    [Fact]
    public void SubcategoryInheritsKindAndHousehold()
    {
        var parent = TestData.Expense(_household);

        var child = TestData.Expense(_household, "Овочі", parent);

        Assert.Equal(parent.Id, child.ParentId);
        Assert.Equal(CategoryKind.Expense, child.Kind);
    }

    [Fact]
    public void OnlyOneLevelOfSubcategoriesIsAllowed()
    {
        var parent = TestData.Expense(_household);
        var child = TestData.Expense(_household, "Овочі", parent);

        var error = Assert.Throws<DomainException>(() => TestData.Expense(_household, "Томати", child));

        Assert.Equal("category.parent.depth", error.Code);
    }

    [Fact]
    public void ParentMustHaveTheSameKind()
    {
        var salary = TestData.Income(_household);

        var error = Assert.Throws<DomainException>(() => TestData.Expense(_household, "Премія", salary));

        Assert.Equal("category.parent.invalid", error.Code);
    }

    [Fact]
    public void ParentMustBelongToTheSameHousehold()
    {
        var foreign = TestData.Expense(HouseholdId.New());

        var error = Assert.Throws<DomainException>(() => TestData.Expense(_household, "Овочі", foreign));

        Assert.Equal("category.parent.invalid", error.Code);
    }

    [Fact]
    public void ArchivedCategoryAcceptsNoTransactionsUntilRestored()
    {
        var category = TestData.Expense(_household);
        category.Archive();

        var error = Assert.Throws<DomainException>(() => category.EnsureAcceptsTransactions(_household, CategoryKind.Expense));
        category.Restore();

        Assert.Equal("category.archived", error.Code);
        category.EnsureAcceptsTransactions(_household, CategoryKind.Expense);
    }

    [Fact]
    public void TransactionMustMatchKindAndHousehold()
    {
        var category = TestData.Expense(_household);

        var wrongKind = Assert.Throws<DomainException>(() => category.EnsureAcceptsTransactions(_household, CategoryKind.Income));
        var wrongHousehold = Assert.Throws<DomainException>(() => category.EnsureAcceptsTransactions(HouseholdId.New(), CategoryKind.Expense));

        Assert.Equal("category.kind.mismatch", wrongKind.Code);
        Assert.Equal("category.household.mismatch", wrongHousehold.Code);
    }
}
