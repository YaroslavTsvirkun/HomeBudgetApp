using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;

namespace HomeBudget.Application.Tests;

/// <summary>A household with an owner, a member and a viewer, backed by in-memory repositories.</summary>
internal sealed class HouseholdFixture
{
    public static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    public HouseholdFixture()
    {
        Household = Household.Create("Сім'я", "UAH", Owner, Now);
        Household.AddMember(Member, HouseholdRole.Member, Now);
        Household.AddMember(Viewer, HouseholdRole.Viewer, Now);
        Households.Add(Household);
        CurrentUser = new FakeCurrentUser(Owner);
        Access = new HouseholdAccess(Households, CurrentUser);
    }

    public UserId Owner { get; } = UserId.New();

    public UserId Member { get; } = UserId.New();

    public UserId Viewer { get; } = UserId.New();

    public Household Household { get; }

    public FakeHouseholdRepository Households { get; } = new();

    public FakeCategoryRepository Categories { get; } = new();

    public FakeBudgetRepository Budgets { get; } = new();

    public FakeTransactionRepository Transactions { get; } = new();

    public FakeRecurringTransactionRepository Recurring { get; } = new();

    public FakeCurrentUser CurrentUser { get; }

    public IHouseholdAccess Access { get; }

    public TimeProvider Time { get; } = new FixedTimeProvider(Now);

    public static DateOnly Today => DateOnly.FromDateTime(Now.UtcDateTime);

    public HouseholdFixture ActingAs(UserId? userId)
    {
        CurrentUser.Id = userId;
        return this;
    }

    public Category AddCategory(CategoryKind kind, string name, Category? parent = null)
    {
        var category = Category.Create(Household.Id, kind, name, parent);
        Categories.Add(category);
        return category;
    }
}
