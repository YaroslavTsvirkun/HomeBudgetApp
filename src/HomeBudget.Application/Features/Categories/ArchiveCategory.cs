using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Categories;

/// <summary>Archives a category together with its sub-categories (history stays intact).</summary>
public static class ArchiveCategory
{
    public sealed record Command(HouseholdId HouseholdId, CategoryId CategoryId);

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var found = await categories.FindInHouseholdAsync(command.HouseholdId, command.CategoryId, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            found.Value.Archive();
            foreach (var child in await categories.ListChildrenAsync(command.CategoryId, cancellationToken))
            {
                child.Archive();
            }

            return Unit.Value;
        }
    }
}
