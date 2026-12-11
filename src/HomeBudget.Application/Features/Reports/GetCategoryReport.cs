using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Reports;

/// <summary>
/// Structure of expenses (or incomes) by category for a period: share of each category, number of operations,
/// average spending per day and change against the previous period of the same length.
/// </summary>
public static class GetCategoryReport
{
    public const int MaxDays = 366 * 3;

    public sealed record Query(HouseholdId HouseholdId, DateOnly From, DateOnly To, CategoryKind Kind);

    public sealed record Response(
        CategoryKind Kind,
        DateOnly From,
        DateOnly To,
        DateOnly PreviousFrom,
        DateOnly PreviousTo,
        IReadOnlyList<CategoryBreakdown> Currencies);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) => rules
            .Period(query.From, query.To, "report.period.invalid")
            .Must(query.To.DayNumber - query.From.DayNumber < MaxDays, "report.period.too_long", $"The period must not exceed {MaxDays} days.")
            .Defined(query.Kind, "category.kind.invalid", "Kind");
    }

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var days = query.To.DayNumber - query.From.DayNumber + 1;
            var previousTo = query.From.AddDays(-1);
            var previousFrom = previousTo.AddDays(1 - days);

            var data = new ReportData(store);
            var categories = await data.CategoriesAsync(query.HouseholdId, cancellationToken);
            var current = await data.AmountsAsync(query.HouseholdId, query.From, query.To, cancellationToken);
            var previous = await data.AmountsAsync(query.HouseholdId, previousFrom, previousTo, cancellationToken);

            return new Response(
                query.Kind,
                query.From,
                query.To,
                previousFrom,
                previousTo,
                ReportCalculator.Breakdown(current, previous, categories, query.Kind, days));
        }
    }
}
