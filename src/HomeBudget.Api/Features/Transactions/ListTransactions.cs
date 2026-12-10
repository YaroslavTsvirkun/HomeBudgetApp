using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Api.Features.Transactions;

public static class ListTransactions
{
    public const int MaxPageSize = 200;

    public sealed record Query(HouseholdId HouseholdId, DateOnly? From, DateOnly? To, CategoryKind? Kind, CategoryId? CategoryId, int Take)
        : IQuery<IReadOnlyList<Response>>;

    public sealed record Response(
        Guid Id,
        CategoryKind Kind,
        Guid CategoryId,
        string CategoryName,
        decimal Amount,
        string Currency,
        DateOnly OccurredOn,
        string? Note,
        string? Counterparty,
        PaymentMethod? PaymentMethod,
        Guid RecordedById,
        string RecordedByName,
        DateTimeOffset CreatedAtUtc,
        Guid? ModifiedById,
        DateTimeOffset? ModifiedAtUtc);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Error!;
            }

            var transactions = store.Transactions.Where(t => t.HouseholdId == query.HouseholdId);
            if (query.From is { } from)
            {
                transactions = transactions.Where(t => t.OccurredOn >= from);
            }

            if (query.To is { } to)
            {
                transactions = transactions.Where(t => t.OccurredOn <= to);
            }

            transactions = query.Kind switch
            {
                CategoryKind.Income => transactions.Where(t => t is Income),
                CategoryKind.Expense => transactions.Where(t => t is Expense),
                _ => transactions,
            };

            if (query.CategoryId is { } categoryId)
            {
                transactions = transactions.Where(t => t.CategoryId == categoryId);
            }

            var result = await (
                    from t in transactions
                    join c in store.Categories on t.CategoryId equals c.Id
                    join u in store.Users on t.RecordedById equals u.Id
                    orderby t.OccurredOn descending, t.CreatedAtUtc descending
                    select new Response(
                        t.Id.Value,
                        c.Kind,
                        c.Id.Value,
                        c.Name,
                        t.Amount.Amount,
                        t.Amount.Currency,
                        t.OccurredOn,
                        t.Note,
                        t is Income ? ((Income)t).Source : ((Expense)t).Payee,
                        t is Expense ? ((Expense)t).PaymentMethod : null,
                        u.Id.Value,
                        u.DisplayName,
                        t.CreatedAtUtc,
                        t.ModifiedById.HasValue ? t.ModifiedById.Value.Value : null,
                        t.ModifiedAtUtc))
                .Take(Math.Clamp(query.Take, 1, MaxPageSize))
                .ToListAsync(cancellationToken);

            return Result<IReadOnlyList<Response>>.Success(result);
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/households/{householdId:guid}/transactions",
                    async (Guid householdId, DateOnly? from, DateOnly? to, CategoryKind? kind, Guid? categoryId, int? take,
                        IQueryHandler<Query, IReadOnlyList<Response>> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(
                            new Query(HouseholdId.From(householdId), from, to, kind,
                                categoryId is { } c ? CategoryId.From(c) : null, take ?? 50),
                            ct)).ToHttpResult())
                .WithTags("Transactions");
    }
}
