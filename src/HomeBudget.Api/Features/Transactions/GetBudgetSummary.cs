using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Api.Features.Transactions;

/// <summary>Totals per category and currency for a period (balance = incomes − expenses).</summary>
public static class GetBudgetSummary
{
    public sealed record Query(HouseholdId HouseholdId, DateOnly From, DateOnly To) : IQuery<Response>;

    public sealed record CategoryTotal(Guid CategoryId, string CategoryName, CategoryKind Kind, string Currency, decimal Total);

    public sealed record CurrencyBalance(string Currency, decimal Incomes, decimal Expenses, decimal Balance);

    public sealed record Response(DateOnly From, DateOnly To, IReadOnlyList<CurrencyBalance> Balances, IReadOnlyList<CategoryTotal> Categories);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            if (query.From > query.To)
            {
                return Error.Validation("summary.period.invalid", "'from' must not be after 'to'.");
            }

            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Error!;
            }

            var totals = await (
                    from t in store.Transactions
                    where t.HouseholdId == query.HouseholdId && t.OccurredOn >= query.From && t.OccurredOn <= query.To
                    join c in store.Categories on t.CategoryId equals c.Id
                    group t.Amount.Amount by new { c.Id, c.Name, c.Kind, t.Amount.Currency } into g
                    select new CategoryTotal(g.Key.Id.Value, g.Key.Name, g.Key.Kind, g.Key.Currency, g.Sum()))
                .ToListAsync(cancellationToken);

            var balances = totals
                .GroupBy(t => t.Currency)
                .Select(g =>
                {
                    var incomes = g.Where(x => x.Kind == CategoryKind.Income).Sum(x => x.Total);
                    var expenses = g.Where(x => x.Kind == CategoryKind.Expense).Sum(x => x.Total);
                    return new CurrencyBalance(g.Key, incomes, expenses, incomes - expenses);
                })
                .OrderBy(b => b.Currency, StringComparer.Ordinal)
                .ToList();

            return new Response(
                query.From,
                query.To,
                balances,
                [.. totals.OrderBy(t => t.Kind).ThenByDescending(t => t.Total)]);
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/households/{householdId:guid}/summary",
                    async (Guid householdId, DateOnly from, DateOnly to, IQueryHandler<Query, Response> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(new Query(HouseholdId.From(householdId), from, to), ct)).ToHttpResult())
                .WithTags("Transactions");
    }
}
