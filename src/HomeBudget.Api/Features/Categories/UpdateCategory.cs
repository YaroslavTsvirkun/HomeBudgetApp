using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Api.Features.Categories;

public static class UpdateCategory
{
    public sealed record Request(string Name, string? Color, string? Icon);

    public sealed record Command(HouseholdId HouseholdId, CategoryId CategoryId, string Name, string? Color, string? Icon) : ICommand<Unit>;

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories, IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Error!;
            }

            var category = await categories.FindAsync(command.CategoryId, cancellationToken);
            if (category is null || category.HouseholdId != command.HouseholdId)
            {
                return Error.NotFound("category.not_found", "Category not found.");
            }

            category.Rename(command.Name);
            category.ChangeAppearance(command.Color, command.Icon);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPut("/households/{householdId:guid}/categories/{categoryId:guid}",
                    async (Guid householdId, Guid categoryId, Request r, ICommandHandler<Command, Unit> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(
                            new Command(HouseholdId.From(householdId), CategoryId.From(categoryId), r.Name, r.Color, r.Icon), ct)).ToHttpResult())
                .WithTags("Categories");
    }
}
