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

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var recurring = app.MapGroup("/households/{householdId:guid}/recurring-transactions").WithTags("Recurring transactions");

        recurring.MapGet("/",
            async (Guid householdId, IQueryHandler<ListRecurringTransactions.Query, ListRecurringTransactions.Response> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new ListRecurringTransactions.Query(HouseholdId.From(householdId)), ct)).ToHttpResult());

        recurring.MapPost("/",
            async (Guid householdId, CreateRequest r, ICommandHandler<CreateRecurringTransaction.Command, Guid> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new CreateRecurringTransaction.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency,
                        r.Frequency, r.Interval ?? 1, r.StartsOn, r.EndsOn, r.Note, r.Counterparty, r.PaymentMethod),
                    ct)).ToCreated(_ => $"/api/households/{householdId}/recurring-transactions"));

        recurring.MapPut("/{recurringId:guid}",
            async (Guid householdId, Guid recurringId, UpdateRequest r, ICommandHandler<UpdateRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new UpdateRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId),
                        CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.Note, r.Counterparty, r.PaymentMethod),
                    ct)).ToHttpResult());

        recurring.MapPost("/{recurringId:guid}/pause",
            async (Guid householdId, Guid recurringId, ICommandHandler<PauseRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new PauseRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult());

        recurring.MapPost("/{recurringId:guid}/resume",
            async (Guid householdId, Guid recurringId, ICommandHandler<ResumeRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new ResumeRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult());

        recurring.MapDelete("/{recurringId:guid}",
            async (Guid householdId, Guid recurringId, ICommandHandler<DeleteRecurringTransaction.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new DeleteRecurringTransaction.Command(HouseholdId.From(householdId), RecurringTransactionId.From(recurringId)), ct)).ToHttpResult());

        // Generates the due occurrences right away instead of waiting for the scheduler.
        recurring.MapPost("/process",
            async (Guid householdId,
                ICommandHandler<ProcessDueRecurringTransactions.Command, ProcessDueRecurringTransactions.Response> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new ProcessDueRecurringTransactions.Command(HouseholdId.From(householdId)), ct)).ToHttpResult());
    }
}
