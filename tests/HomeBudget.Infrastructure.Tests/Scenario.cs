using HomeBudget.Application.Features.Categories;
using HomeBudget.Application.Features.Households;
using HomeBudget.Application.Features.Transactions;
using HomeBudget.Application.Features.Users;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Infrastructure.Tests;

/// <summary>Власник із власним домогосподарством і категоріями: окремі дані для кожного тесту.</summary>
internal sealed class Scenario
{
    private Scenario(PostgresFixture fixture, UserId owner, HouseholdId household, CategoryId groceries, CategoryId salary)
    {
        Fixture = fixture;
        Owner = owner;
        Household = household;
        Groceries = groceries;
        Salary = salary;
    }

    public PostgresFixture Fixture { get; }

    public UserId Owner { get; }

    public HouseholdId Household { get; }

    public CategoryId Groceries { get; }

    public CategoryId Salary { get; }

    public static DateOnly Today => DateOnly.FromDateTime(PostgresFixture.Now.UtcDateTime);

    public static async Task<Scenario> CreateAsync(PostgresFixture fixture)
    {
        var owner = await SignUpAsync(fixture, "Олена");
        fixture.CurrentUser.Id = owner;
        var household = HouseholdId.From((await fixture.SendAsync<CreateHousehold.Command, Guid>(new CreateHousehold.Command("Сім'я", "UAH"))).Value);
        var groceries = await CategoryAsync(fixture, household, "Продукти", CategoryKind.Expense);
        var salary = await CategoryAsync(fixture, household, "Зарплата", CategoryKind.Income);
        return new Scenario(fixture, owner, household, groceries, salary);
    }

    /// <summary>Перший вхід через провайдера створює локального користувача з унікальним e-mail.</summary>
    public static async Task<UserId> SignUpAsync(PostgresFixture fixture, string name)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        var subject = Guid.NewGuid().ToString("N");
        var result = await fixture.SendAsync<SignInExternalUser.Command, Guid>(
            new SignInExternalUser.Command(subject, $"{subject}@example.test", true, name));
        return UserId.From(result.Value);
    }

    public async Task<TransactionId> ExpenseAsync(decimal amount, DateOnly occurredOn, string currency = "UAH", string? payee = null)
    {
        var result = await Fixture.SendAsync<RecordExpense.Command, RecordExpense.Response>(
            new RecordExpense.Command(Household, Groceries, amount, currency, occurredOn, PaymentMethod.Card, null, payee));
        return TransactionId.From(result.Value.Id);
    }

    public async Task<TransactionId> IncomeAsync(decimal amount, DateOnly occurredOn)
    {
        var result = await Fixture.SendAsync<RecordIncome.Command, Guid>(new RecordIncome.Command(Household, Salary, amount, "UAH", occurredOn, null, null));
        return TransactionId.From(result.Value);
    }

    private static async Task<CategoryId> CategoryAsync(PostgresFixture fixture, HouseholdId household, string name, CategoryKind kind)
    {
        var result = await fixture.SendAsync<CreateCategory.Command, Guid>(new CreateCategory.Command(household, name, kind, null, null, null));
        return CategoryId.From(result.Value);
    }
}
