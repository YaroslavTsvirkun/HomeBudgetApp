using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Budgets;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Api.Features;

internal sealed class BudgetEndpoints : IEndpoint
{
    public sealed record CreateRequest(Guid CategoryId, decimal Limit, string? Currency, int? AlertThresholdPercent);

    public sealed record UpdateRequest(decimal Limit, string Currency, int AlertThresholdPercent);

    public void MapEndpoint(ApiRoutes routes)
    {
        var budgets = routes.Household.MapGroup("/budgets").WithTags("Budgets");

        budgets.MapGet("/",
                async (Guid householdId, int? year, int? month, IQueryHandler<GetBudgetStatus.Query, GetBudgetStatus.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetBudgetStatus.Query(HouseholdId.From(householdId), year, month), ct)).ToHttpResult())
            .WithSummary("Стан усіх лімітів за місяць")
            .WithDescription("Витрачено, залишок і прогноз на кінець місяця; без year і month — поточний місяць.")
            .Produces<GetBudgetStatus.Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        budgets.MapGet("/{budgetId:guid}",
                async (Guid householdId, Guid budgetId, IQueryHandler<GetBudget.Query, GetBudget.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetBudget.Query(HouseholdId.From(householdId), BudgetId.From(budgetId)), ct)).ToHttpResult())
            .WithName(RouteNames.GetBudget)
            .WithSummary("Налаштування одного ліміту")
            .Produces<GetBudget.Response>();

        budgets.MapPost("/",
                async (Guid householdId, CreateRequest r, ICommandHandler<CreateBudget.Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new CreateBudget.Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Limit, r.Currency, r.AlertThresholdPercent),
                        ct)).ToCreatedAtRoute(RouteNames.GetBudget, id => new { householdId, budgetId = id }))
            .WithSummary("Встановити ліміт для категорії витрат")
            .Produces<CreatedResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        budgets.MapPut("/{budgetId:guid}",
                async (Guid householdId, Guid budgetId, UpdateRequest r, ICommandHandler<UpdateBudget.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new UpdateBudget.Command(HouseholdId.From(householdId), BudgetId.From(budgetId), r.Limit, r.Currency, r.AlertThresholdPercent),
                        ct)).ToHttpResult())
            .WithSummary("Змінити ліміт або поріг попередження")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        budgets.MapDelete("/{budgetId:guid}",
                async (Guid householdId, Guid budgetId, ICommandHandler<DeleteBudget.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new DeleteBudget.Command(HouseholdId.From(householdId), BudgetId.From(budgetId)), ct)).ToHttpResult())
            .WithSummary("Видалити ліміт")
            .Produces(StatusCodes.Status204NoContent);
    }
}
