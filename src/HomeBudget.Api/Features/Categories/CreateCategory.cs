using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Api.Features.Categories;

public static class CreateCategory
{
    public sealed record Request(string Name, CategoryKind Kind, Guid? ParentId, string? Color, string? Icon);

    public sealed record Command(HouseholdId HouseholdId, string Name, CategoryKind Kind, CategoryId? ParentId, string? Color, string? Icon)
        : ICommand<Guid>;

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories, IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Error!;
            }

            Category? parent = null;
            if (command.ParentId is { } parentId)
            {
                parent = await categories.FindAsync(parentId, cancellationToken);
                if (parent is null || parent.HouseholdId != command.HouseholdId)
                {
                    return Error.NotFound("category.parent.not_found", "Parent category not found.");
                }
            }

            if (await categories.NameExistsAsync(command.HouseholdId, command.Kind, command.Name, cancellationToken))
            {
                return Error.Conflict("category.name.taken", "A category with this name already exists.");
            }

            var category = Category.Create(command.HouseholdId, command.Kind, command.Name, parent);
            category.ChangeAppearance(command.Color, command.Icon);
            categories.Add(category);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return category.Id.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/households/{householdId:guid}/categories",
                    async (Guid householdId, Request r, ICommandHandler<Command, Guid> handler, CancellationToken ct) =>
                    {
                        var command = new Command(
                            HouseholdId.From(householdId), r.Name, r.Kind,
                            r.ParentId is { } p ? CategoryId.From(p) : null, r.Color, r.Icon);
                        return (await handler.HandleAsync(command, ct)).ToHttpResult(id =>
                            TypedResults.Created($"/api/households/{householdId}/categories/{id}", new { id }));
                    })
                .WithTags("Categories");
    }
}
