using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Categories;

/// <summary>
/// Returns an archived category to use. Refused when its parent is still archived or when an active
/// category with the same name has been created meanwhile.
/// </summary>
public static class RestoreCategory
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

            var category = found.Value;
            if (!category.IsArchived)
            {
                return Unit.Value;
            }

            if (category.ParentId is { } parentId && await categories.FindAsync(parentId, cancellationToken) is { IsArchived: true })
            {
                return Failure.Conflict("category.parent.archived", "Restore the parent category first.");
            }

            if (await categories.NameExistsAsync(command.HouseholdId, category.Kind, category.Name, cancellationToken))
            {
                return CategoryFailures.NameTaken;
            }

            category.Restore();
            return Unit.Value;
        }
    }
}
