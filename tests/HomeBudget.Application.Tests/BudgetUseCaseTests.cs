using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Budgets;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Tests;

public sealed class BudgetUseCaseTests
{
    private readonly HouseholdFixture _fixture = new();

    [Fact]
    public async Task OwnerSetsABudgetInTheHouseholdCurrency()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");

        var result = await Handle(new CreateBudget.Command(_fixture.Household.Id, groceries.Id, 8000m, null, null));

        Assert.True(result.IsSuccess);
        var budget = Assert.Single(_fixture.Budgets.Items);
        Assert.Equal("UAH", budget.Limit.Currency);
        Assert.Equal(80, budget.AlertThresholdPercent);
    }

    [Fact]
    public async Task SecondBudgetForTheSameCategoryIsAConflict()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");
        await Handle(new CreateBudget.Command(_fixture.Household.Id, groceries.Id, 8000m, null, null));

        var result = await Handle(new CreateBudget.Command(_fixture.Household.Id, groceries.Id, 9000m, null, null));

        Assert.Equal(FailureKind.Conflict, result.Failure!.Kind);
        Assert.Single(_fixture.Budgets.Items);
    }

    [Fact]
    public async Task MembersCannotManageBudgets()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");
        _fixture.ActingAs(_fixture.Member);

        var result = await Handle(new CreateBudget.Command(_fixture.Household.Id, groceries.Id, 8000m, null, null));

        Assert.Equal(FailureKind.Forbidden, result.Failure!.Kind);
    }

    [Fact]
    public async Task OutsidersDoNotLearnTheHouseholdExists()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");
        _fixture.ActingAs(UserId.New());

        var result = await Handle(new CreateBudget.Command(_fixture.Household.Id, groceries.Id, 8000m, null, null));

        Assert.Equal(FailureKind.NotFound, result.Failure!.Kind);
    }

    [Fact]
    public async Task CategoryOfAnotherHouseholdIsNotFound()
    {
        var foreign = Category.Create(HouseholdId.New(), CategoryKind.Expense, "Чуже");
        _fixture.Categories.Add(foreign);

        var result = await Handle(new CreateBudget.Command(_fixture.Household.Id, foreign.Id, 8000m, null, null));

        Assert.Equal(FailureKind.NotFound, result.Failure!.Kind);
    }

    [Theory]
    [InlineData(0, null, 80)]
    [InlineData(10.001, null, 80)]
    [InlineData(100, "UA1", 80)]
    [InlineData(100, null, 0)]
    public void ValidatorRejectsMalformedBudgets(double limit, string? currency, int threshold)
    {
        var failures = new CreateBudget.Validator().Validate(
            new CreateBudget.Command(_fixture.Household.Id, CategoryId.New(), (decimal)limit, currency, threshold));

        Assert.NotEmpty(failures);
    }

    private Task<Result<Guid>> Handle(CreateBudget.Command command) =>
        new CreateBudget.Handler(_fixture.Access, _fixture.Categories, _fixture.Budgets).HandleAsync(command, TestContext.Current.CancellationToken);
}

public sealed class BudgetCoverageTests
{
    [Fact]
    public void ParentBudgetCoversSubcategoriesInTheLimitCurrencyOnly()
    {
        var householdId = HouseholdId.New();
        var transport = Category.Create(householdId, CategoryKind.Expense, "Транспорт");
        var fuel = Category.Create(householdId, CategoryKind.Expense, "Пальне", transport);
        var food = Category.Create(householdId, CategoryKind.Expense, "Їжа");
        var budget = Domain.Budgets.Budget.Create(householdId, transport, Domain.Transactions.Money.Create(5000m, "UAH"));
        CategoryNode[] categories =
        [
            new(transport.Id, null, transport.Name),
            new(fuel.Id, transport.Id, fuel.Name),
            new(food.Id, null, food.Name),
        ];
        CategorySpending[] spending =
        [
            new(transport.Id, "UAH", 300m),
            new(fuel.Id, "UAH", 1200m),
            new(fuel.Id, "EUR", 50m),
            new(food.Id, "UAH", 4000m),
        ];

        Assert.Equal(1500m, BudgetCoverage.SpentFor(budget, categories, spending));
    }
}
