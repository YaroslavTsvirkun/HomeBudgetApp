using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Recurring;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Api.Features;

internal sealed class RecurringTransactionEndpoints : IEndpoint
{
    public sealed record CreateRequest(
        Guid CategoryId,
        decimal Amount,
        string? Currency,
        RecurrenceFrequency Frequency,
        int? Interval,
        DateOnly StartsOn,
        DateOnly? EndsOn,
        string? Note,
        string? Counterparty,
        PaymentMethod? PaymentMethod);

    public sealed record UpdateRequest(
        Guid CategoryId, decimal Amount, string Currency, string? Note, string? Counterparty, PaymentMethod? PaymentMethod);

    public void MapEndpoint(ApiRoutes routes)
    {
        var recurring = routes.Household.MapGroup("/recurring-transactions").WithTags("Recurring transactions");

        recurring.MapGet("/",
                async (Guid householdId, IQueryHandler<ListRecurringTransactions.Query, ListRecurringTransactions.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new ListRecurringTransactions.Query(HouseholdId.From(householdId)), ct)).ToHttpResult())
            .WithSummary("Шаблони регулярних операцій і місячне навантаження")
            .Produces<ListRecurringTransactions.Response>();

        recurring.MapGet("/{recurringId:guid}",
                async (Guid householdId, Guid recurringId,
                    IQueryHandler<GetRecurringTransaction.Query, ListRecurringTransactions.Item> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new GetRecurringTransaction.Query(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult())
            .WithName(RouteNames.GetRecurringTransaction)
            .WithSummary("Один шаблон регулярної операції")
            .Produces<ListRecurringTransactions.Item>();

        recurring.MapPost("/",
                async (Guid householdId, CreateRequest r, ICommandHandler<CreateRecurringTransaction.Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new CreateRecurringTransaction.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency,
                            r.Frequency, r.Interval ?? 1, r.StartsOn, r.EndsOn, r.Note, r.Counterparty, r.PaymentMethod),
                        ct)).ToCreatedAtRoute(RouteNames.GetRecurringTransaction, id => new { householdId, recurringId = id }))
            .WithSummary("Створити шаблон регулярної операції")
            .Produces<CreatedResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        recurring.MapPut("/{recurringId:guid}",
                async (Guid householdId, Guid recurringId, UpdateRequest r, ICommandHandler<UpdateRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new UpdateRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId),
                            CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.Note, r.Counterparty, r.PaymentMethod),
                        ct)).ToHttpResult())
            .WithSummary("Змінити суму, категорію чи опис шаблону")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        recurring.MapPost("/{recurringId:guid}/pause",
                async (Guid householdId, Guid recurringId, ICommandHandler<PauseRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new PauseRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult())
            .WithSummary("Призупинити шаблон")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

        recurring.MapPost("/{recurringId:guid}/resume",
                async (Guid householdId, Guid recurringId, ICommandHandler<ResumeRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new ResumeRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult())
            .WithSummary("Відновити призупинений шаблон")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

        recurring.MapDelete("/{recurringId:guid}",
                async (Guid householdId, Guid recurringId, ICommandHandler<DeleteRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new DeleteRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult())
            .WithSummary("Видалити шаблон (створені ним операції лишаються)")
            .Produces(StatusCodes.Status204NoContent);

        recurring.MapPost("/process",
                async (Guid householdId,
                    ICommandHandler<ProcessDueRecurringTransactions.Command, ProcessDueRecurringTransactions.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new ProcessDueRecurringTransactions.Command(HouseholdId.From(householdId)), ct)).ToHttpResult())
            .WithSummary("Згенерувати належні операції зараз")
            .WithDescription("Не чекаючи на планувальник; повторний виклик не створює дублікатів.")
            .Produces<ProcessDueRecurringTransactions.Response>();
    }
}
