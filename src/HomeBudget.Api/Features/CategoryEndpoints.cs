using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Categories;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Api.Features;

internal sealed class CategoryEndpoints : IEndpoint
{
    public sealed record CreateRequest(string Name, CategoryKind Kind, Guid? ParentId, string? Color, string? Icon);

    public sealed record UpdateRequest(string Name, string? Color, string? Icon);

    public void MapEndpoint(ApiRoutes routes)
    {
        var categories = routes.Household.MapGroup("/categories").WithTags("Categories");

        categories.MapGet("/",
                async (Guid householdId, CategoryKind? kind, bool? includeArchived,
                    IQueryHandler<ListCategories.Query, IReadOnlyList<ListCategories.Response>> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new ListCategories.Query(HouseholdId.From(householdId), kind, includeArchived ?? false), ct)).ToHttpResult())
            .WithSummary("Категорії домогосподарства")
            .Produces<IReadOnlyList<ListCategories.Response>>();

        categories.MapGet("/{categoryId:guid}",
                async (Guid householdId, Guid categoryId, IQueryHandler<GetCategory.Query, ListCategories.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetCategory.Query(HouseholdId.From(householdId), CategoryId.From(categoryId)), ct)).ToHttpResult())
            .WithName(RouteNames.GetCategory)
            .WithSummary("Одна категорія")
            .Produces<ListCategories.Response>();

        categories.MapPost("/",
                async (Guid householdId, CreateRequest r, ICommandHandler<CreateCategory.Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new CreateCategory.Command(HouseholdId.From(householdId), r.Name, r.Kind,
                            r.ParentId is { } parentId ? CategoryId.From(parentId) : null, r.Color, r.Icon),
                        ct)).ToCreatedAtRoute(RouteNames.GetCategory, id => new { householdId, categoryId = id }))
            .WithSummary("Створити категорію або підкатегорію")
            .Produces<CreatedResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        categories.MapPut("/{categoryId:guid}",
                async (Guid householdId, Guid categoryId, UpdateRequest r, ICommandHandler<UpdateCategory.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(
                        new UpdateCategory.Command(HouseholdId.From(householdId), CategoryId.From(categoryId), r.Name, r.Color, r.Icon), ct)).ToHttpResult())
            .WithSummary("Змінити назву, колір чи значок категорії")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        categories.MapDelete("/{categoryId:guid}",
                async (Guid householdId, Guid categoryId, ICommandHandler<ArchiveCategory.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new ArchiveCategory.Command(HouseholdId.From(householdId), CategoryId.From(categoryId)), ct)).ToHttpResult())
            .WithSummary("Архівувати категорію разом із підкатегоріями")
            .Produces(StatusCodes.Status204NoContent);

        categories.MapPost("/{categoryId:guid}/restore",
                async (Guid householdId, Guid categoryId, ICommandHandler<RestoreCategory.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new RestoreCategory.Command(HouseholdId.From(householdId), CategoryId.From(categoryId)), ct)).ToHttpResult())
            .WithSummary("Відновити архівну категорію")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
