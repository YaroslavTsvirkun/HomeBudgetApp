using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Audit;
using HomeBudget.Application.Features.Reports;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Api.Features;

internal sealed class ReportEndpoints : IEndpoint
{
    public const int DefaultAuditPageSize = 50;

    public void MapEndpoint(ApiRoutes routes)
    {
        var reports = routes.Household.MapGroup("/reports").WithTags("Reports");

        reports.MapGet("/summary",
                async (Guid householdId, DateOnly from, DateOnly to, IQueryHandler<GetBudgetSummary.Query, GetBudgetSummary.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetBudgetSummary.Query(HouseholdId.From(householdId), from, to), ct)).ToHttpResult())
            .WithSummary("Доходи, витрати й баланс за період за валютами")
            .Produces<GetBudgetSummary.Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        reports.MapGet("/trend",
                async (Guid householdId, DateOnly? from, DateOnly? to, IQueryHandler<GetMonthlyTrend.Query, GetMonthlyTrend.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetMonthlyTrend.Query(HouseholdId.From(householdId), from, to), ct)).ToHttpResult())
            .WithSummary("Помісячна динаміка доходів і витрат")
            .Produces<GetMonthlyTrend.Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        reports.MapGet("/categories",
                async (Guid householdId, DateOnly from, DateOnly to, CategoryKind? kind,
                    IQueryHandler<GetCategoryReport.Query, GetCategoryReport.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new GetCategoryReport.Query(HouseholdId.From(householdId), from, to, kind ?? CategoryKind.Expense), ct)).ToHttpResult())
            .WithSummary("Структура за категоріями з порівнянням із попереднім періодом")
            .Produces<GetCategoryReport.Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        routes.Household.MapGet("/audit",
                async (Guid householdId, Guid? entityId, int? take,
                    IQueryHandler<GetAuditTrail.Query, IReadOnlyList<GetAuditTrail.Response>> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetAuditTrail.Query(HouseholdId.From(householdId), entityId, take ?? DefaultAuditPageSize), ct)).ToHttpResult())
            .WithTags("Audit")
            .WithSummary("Журнал змін із перевіркою підписів")
            .Produces<IReadOnlyList<GetAuditTrail.Response>>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
