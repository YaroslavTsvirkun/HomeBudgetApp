using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;

namespace HomeBudget.Domain.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    public static Household Household(UserId owner) => Domain.Households.Household.Create("Сім'я", "UAH", owner, Now);

    public static Category Expense(HouseholdId householdId, string name = "Продукти", Category? parent = null) =>
        Category.Create(householdId, CategoryKind.Expense, name, parent);

    public static Category Income(HouseholdId householdId, string name = "Зарплата") =>
        Category.Create(householdId, CategoryKind.Income, name);
}
