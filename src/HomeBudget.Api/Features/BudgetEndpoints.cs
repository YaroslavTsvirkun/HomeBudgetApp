using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Budgets;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Api.Features;

internal sealed class BudgetEndpoints : IEndpoint
{
    public sealed record CreateRequest(Guid CategoryId, decimal Limit, string? Currency, int? AlertThresholdPercent);

    public sealed record UpdateRequest(decimal Limit, string Currency, int AlertThresholdPercent);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var budgets = app.MapGroup("/households/{householdId:guid}/budgets").WithTags("Budgets");

        budgets.MapGet("/",
            async (Guid householdId, int? year, int? month, IQueryHandler<GetBudgetStatus.Query, GetBudgetStatus.Response> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new GetBudgetStatus.Query(HouseholdId.From(householdId), year, month), ct)).ToHttpResult());

        budgets.MapPost("/",
            async (Guid householdId, CreateRequest r, ICommandHandler<CreateBudget.Command, Guid> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new CreateBudget.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Limit, r.Currency, r.AlertThresholdPercent),
                    ct)).ToCreated(_ => $"/api/households/{householdId}/budgets"));

        budgets.MapPut("/{budgetId:guid}",
            async (Guid householdId, Guid budgetId, UpdateRequest r, ICommandHandler<UpdateBudget.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(
                    new UpdateBudget.Command(HouseholdId.From(householdId), BudgetId.From(budgetId), r.Limit, r.Currency, r.AlertThresholdPercent),
                    ct)).ToHttpResult());

        budgets.MapDelete("/{budgetId:guid}",
            async (Guid householdId, Guid budgetId, ICommandHandler<DeleteBudget.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new DeleteBudget.Command(HouseholdId.From(householdId), BudgetId.From(budgetId)), ct)).ToHttpResult());
    }
}
