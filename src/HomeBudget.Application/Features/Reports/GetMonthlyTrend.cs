using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Features.Reports;

/// <summary>Month-by-month incomes, expenses, balance, savings rate and running balance.</summary>
public static class GetMonthlyTrend
{
    public const int MaxMonths = 36;
    public const int DefaultMonths = 12;

    /// <param name="From">First month (any day of it); defaults to <see cref="DefaultMonths"/> months back.</param>
    /// <param name="To">Last month (any day of it); defaults to the current month.</param>
    public sealed record Query(HouseholdId HouseholdId, DateOnly? From, DateOnly? To);

    public sealed record Response(string FromMonth, string ToMonth, IReadOnlyList<CurrencyTrend> Currencies);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) => rules
            .Period(query.From, query.To, "trend.period.invalid")
            .Must(query.From is null || query.To is null || MonthsBetween(query.From.Value, query.To.Value) <= MaxMonths,
                "trend.period.too_long", $"The period must not exceed {MaxMonths} months.");
    }

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access, TimeProvider timeProvider)
        : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
            var lastMonth = FirstDayOfMonth(query.To ?? today);
            var firstMonth = FirstDayOfMonth(query.From ?? lastMonth.AddMonths(1 - DefaultMonths));
            var monthCount = MonthsBetween(firstMonth, lastMonth);
            if (monthCount > MaxMonths)
            {
                return Failure.Validation("trend.period.too_long", $"The period must not exceed {MaxMonths} months.");
            }

            var data = new ReportData(store);
            var categories = await data.CategoriesAsync(query.HouseholdId, cancellationToken);
            var amounts = await data.MonthlyAmountsAsync(query.HouseholdId, firstMonth, lastMonth.AddMonths(1).AddDays(-1), cancellationToken);

            return new Response(
                $"{firstMonth:yyyy-MM}",
                $"{lastMonth:yyyy-MM}",
                ReportCalculator.Trend(amounts, categories, firstMonth, monthCount));
        }
    }

    /// <summary>Number of calendar months from <paramref name="from"/> to <paramref name="to"/>, both inclusive.</summary>
    internal static int MonthsBetween(DateOnly from, DateOnly to) => ((to.Year - from.Year) * 12) + to.Month - from.Month + 1;

    private static DateOnly FirstDayOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
}
