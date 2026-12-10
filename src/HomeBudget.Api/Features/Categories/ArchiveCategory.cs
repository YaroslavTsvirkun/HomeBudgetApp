using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Api.Features.Categories;

/// <summary>Categories are archived instead of deleted so that historical transactions stay classified.</summary>
public static class ArchiveCategory
{
    public sealed record Command(HouseholdId HouseholdId, CategoryId CategoryId) : ICommand<Unit>;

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

            category.Archive();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapDelete("/households/{householdId:guid}/categories/{categoryId:guid}",
                    async (Guid householdId, Guid categoryId, ICommandHandler<Command, Unit> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(new Command(HouseholdId.From(householdId), CategoryId.From(categoryId)), ct)).ToHttpResult())
                .WithTags("Categories");
    }
}
