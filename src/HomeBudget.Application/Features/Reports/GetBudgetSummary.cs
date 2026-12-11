using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Reports;

/// <summary>Totals per category and currency for a period (balance = incomes − expenses).</summary>
public static class GetBudgetSummary
{
    public sealed record Query(HouseholdId HouseholdId, DateOnly From, DateOnly To);

    public sealed record CategoryTotal(Guid CategoryId, string CategoryName, CategoryKind Kind, string Currency, decimal Total, int Count);

    public sealed record Response(DateOnly From, DateOnly To, IReadOnlyList<CurrencyBalance> Balances, IReadOnlyList<CategoryTotal> Categories);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) => rules.Period(query.From, query.To, "summary.period.invalid");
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

            var data = new ReportData(store);
            var categories = await data.CategoriesAsync(query.HouseholdId, cancellationToken);
            var amounts = await data.AmountsAsync(query.HouseholdId, query.From, query.To, cancellationToken);

            var totals = amounts
                .Select(a => new CategoryTotal(a.CategoryId.Value, categories[a.CategoryId].Name, categories[a.CategoryId].Kind, a.Currency, a.Total, a.Count))
                .OrderBy(t => t.Kind)
                .ThenByDescending(t => t.Total)
                .ToList();

            return new Response(query.From, query.To, ReportCalculator.Balances(amounts, categories), totals);
        }
    }
}
