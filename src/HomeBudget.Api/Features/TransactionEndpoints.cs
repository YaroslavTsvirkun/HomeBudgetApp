using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Transactions;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Api.Features;

internal sealed class TransactionEndpoints : IEndpoint
{
    public const int DefaultPageSize = 100;

    public sealed record IncomeRequest(Guid CategoryId, decimal Amount, string? Currency, DateOnly OccurredOn, string? Note, string? Source);

    public sealed record ExpenseRequest(
        Guid CategoryId, decimal Amount, string? Currency, DateOnly OccurredOn, PaymentMethod PaymentMethod, string? Note, string? Payee);

    public sealed record UpdateRequest(
        Guid CategoryId, decimal Amount, string Currency, DateOnly OccurredOn, string? Note, string? Counterparty, PaymentMethod? PaymentMethod);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var household = app.MapGroup("/households/{householdId:guid}").WithTags("Transactions");

        household.MapPost("/incomes",
            async (Guid householdId, IncomeRequest r, ICommandHandler<RecordIncome.Command, Guid> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new RecordIncome.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.OccurredOn, r.Note, r.Source),
                    ct)).ToCreated(id => $"/api/households/{householdId}/transactions/{id}"));

        household.MapPost("/expenses",
            async (Guid householdId, ExpenseRequest r, ICommandHandler<RecordExpense.Command, RecordExpense.Response> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new RecordExpense.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.OccurredOn,
                        r.PaymentMethod, r.Note, r.Payee),
                    ct)).ToHttpResult(response => TypedResults.Created($"/api/households/{householdId}/transactions/{response.Id}", response)));

        household.MapGet("/transactions",
            async (Guid householdId, DateOnly? from, DateOnly? to, CategoryKind? kind, Guid? categoryId, bool? deleted, int? take,
                IQueryHandler<ListTransactions.Query, IReadOnlyList<ListTransactions.Response>> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new ListTransactions.Query(HouseholdId.From(householdId), from, to, kind,
                        categoryId is { } id ? CategoryId.From(id) : null, deleted ?? false, take ?? DefaultPageSize),
                    ct)).ToHttpResult());

        household.MapPut("/transactions/{transactionId:guid}",
            async (Guid householdId, Guid transactionId, UpdateRequest r, ICommandHandler<UpdateTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new UpdateTransaction.Command(HouseholdId.From(householdId), TransactionId.From(transactionId), CategoryId.From(r.CategoryId),
                        r.Amount, r.Currency, r.OccurredOn, r.Note, r.Counterparty, r.PaymentMethod),
                    ct)).ToHttpResult());

        household.MapDelete("/transactions/{transactionId:guid}",
            async (Guid householdId, Guid transactionId, ICommandHandler<DeleteTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new DeleteTransaction.Command(HouseholdId.From(householdId), TransactionId.From(transactionId)), ct)).ToHttpResult());

        household.MapPost("/transactions/{transactionId:guid}/restore",
            async (Guid householdId, Guid transactionId, ICommandHandler<RestoreTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new RestoreTransaction.Command(HouseholdId.From(householdId), TransactionId.From(transactionId)), ct)).ToHttpResult());
    }
}
