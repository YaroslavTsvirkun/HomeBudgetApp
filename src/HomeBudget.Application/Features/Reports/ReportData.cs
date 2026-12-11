using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Reports;

/// <summary>Category attributes needed by reports.</summary>
public sealed record CategoryInfo(CategoryId Id, string Name, CategoryKind Kind, CategoryId? ParentId);

/// <summary>Sum and number of transactions of one category in one currency.</summary>
public sealed record CategoryAmount(CategoryId CategoryId, string Currency, decimal Total, int Count);

/// <summary>Same as <see cref="CategoryAmount"/> for one calendar month.</summary>
public sealed record MonthlyCategoryAmount(int Year, int Month, CategoryId CategoryId, string Currency, decimal Total);

/// <summary>Aggregated read queries shared by the reports (grouping runs in the database).</summary>
internal sealed class ReportData(IBudgetReadStore store)
{
    public Task<Dictionary<CategoryId, CategoryInfo>> CategoriesAsync(HouseholdId householdId, CancellationToken cancellationToken) =>
        store.Categories
            .Where(c => c.HouseholdId == householdId)
            .Select(c => new CategoryInfo(c.Id, c.Name, c.Kind, c.ParentId))
            .ToDictionaryAsync(c => c.Id, cancellationToken);

    public Task<List<CategoryAmount>> AmountsAsync(HouseholdId householdId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        store.Transactions
            .Where(t => t.HouseholdId == householdId && t.OccurredOn >= from && t.OccurredOn <= to)
            .GroupBy(t => new { t.CategoryId, t.Amount.Currency })
            .Select(g => new CategoryAmount(g.Key.CategoryId, g.Key.Currency, g.Sum(t => t.Amount.Amount), g.Count()))
            .ToListAsync(cancellationToken);

    public Task<List<MonthlyCategoryAmount>> MonthlyAmountsAsync(HouseholdId householdId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        store.Transactions
            .Where(t => t.HouseholdId == householdId && t.OccurredOn >= from && t.OccurredOn <= to)
            .GroupBy(t => new { t.OccurredOn.Year, t.OccurredOn.Month, t.CategoryId, t.Amount.Currency })
            .Select(g => new MonthlyCategoryAmount(g.Key.Year, g.Key.Month, g.Key.CategoryId, g.Key.Currency, g.Sum(t => t.Amount.Amount)))
            .ToListAsync(cancellationToken);
}
