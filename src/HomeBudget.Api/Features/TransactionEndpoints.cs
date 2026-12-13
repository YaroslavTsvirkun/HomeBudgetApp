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

    public void MapEndpoint(ApiRoutes routes)
    {
        var household = routes.Household.MapGroup("").WithTags("Transactions");

        household.MapPost("/incomes",
                async (Guid householdId, IncomeRequest r, ICommandHandler<RecordIncome.Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new RecordIncome.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.OccurredOn, r.Note, r.Source),
                        ct)).ToCreatedAtRoute(RouteNames.GetTransaction, id => new { householdId, transactionId = id }))
            .WithSummary("Внести дохід")
            .Produces<CreatedResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        household.MapPost("/expenses",
                async (Guid householdId, ExpenseRequest r, ICommandHandler<RecordExpense.Command, RecordExpense.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new RecordExpense.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.OccurredOn,
                            r.PaymentMethod, r.Note, r.Payee),
                        ct)).ToHttpResult(response =>
                        TypedResults.CreatedAtRoute(response, RouteNames.GetTransaction, new { householdId, transactionId = response.Id })))
            .WithSummary("Внести витрату")
            .WithDescription("Якщо витрата наблизила бюджет категорії до ліміту або перевищила його, відповідь містить budgetAlert.")
            .Produces<RecordExpense.Response>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        household.MapGet("/transactions",
                async (Guid householdId, DateOnly? from, DateOnly? to, CategoryKind? kind, Guid? categoryId, bool? deleted, int? take, string? cursor,
                    IQueryHandler<ListTransactions.Query, ListTransactions.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new ListTransactions.Query(HouseholdId.From(householdId), from, to, kind,
                            categoryId is { } id ? CategoryId.From(id) : null, deleted ?? false, take ?? DefaultPageSize, cursor),
                        ct)).ToHttpResult())
            .WithSummary("Сторінка транзакцій за фільтром")
            .WithDescription("Від найновіших. Наступну сторінку повертає той самий запит із cursor = nextCursor; totals рахуються за всім фільтром.")
            .Produces<ListTransactions.Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        household.MapGet("/transactions/{transactionId:guid}",
                async (Guid householdId, Guid transactionId, IQueryHandler<GetTransaction.Query, ListTransactions.Item> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetTransaction.Query(HouseholdId.From(householdId), TransactionId.From(transactionId)), ct)).ToHttpResult())
            .WithName(RouteNames.GetTransaction)
            .WithSummary("Одна транзакція")
            .Produces<ListTransactions.Item>();

        household.MapPut("/transactions/{transactionId:guid}",
                async (Guid householdId, Guid transactionId, UpdateRequest r, ICommandHandler<UpdateTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new UpdateTransaction.Command(HouseholdId.From(householdId), TransactionId.From(transactionId), CategoryId.From(r.CategoryId),
                            r.Amount, r.Currency, r.OccurredOn, r.Note, r.Counterparty, r.PaymentMethod),
                        ct)).ToHttpResult())
            .WithSummary("Змінити транзакцію")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        household.MapDelete("/transactions/{transactionId:guid}",
                async (Guid householdId, Guid transactionId, ICommandHandler<DeleteTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new DeleteTransaction.Command(HouseholdId.From(householdId), TransactionId.From(transactionId)), ct)).ToHttpResult())
            .WithSummary("Видалити транзакцію (логічно)")
            .Produces(StatusCodes.Status204NoContent);

        household.MapPost("/transactions/{transactionId:guid}/restore",
                async (Guid householdId, Guid transactionId, ICommandHandler<RestoreTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new RestoreTransaction.Command(HouseholdId.From(householdId), TransactionId.From(transactionId)), ct)).ToHttpResult())
            .WithSummary("Відновити видалену транзакцію")
            .Produces(StatusCodes.Status204NoContent);
    }
}
