using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Categories;

public static class CreateCategory
{
    public sealed record Command(HouseholdId HouseholdId, string Name, CategoryKind Kind, CategoryId? ParentId, string? Color, string? Icon);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Required(command.Name, Category.NameMaxLength, "category.name.invalid", "Category name")
            .Defined(command.Kind, "category.kind.invalid", "Kind")
            .MaxLength(command.Icon, Category.IconMaxLength, "category.icon.invalid", "Icon");
    }

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            Category? parent = null;
            if (command.ParentId is { } parentId)
            {
                var found = await categories.FindInHouseholdAsync(command.HouseholdId, parentId, cancellationToken);
                if (!found.IsSuccess)
                {
                    return Failure.NotFound("category.parent.not_found", "Parent category not found.");
                }

                parent = found.Value;
            }

            if (await categories.NameExistsAsync(command.HouseholdId, command.Kind, command.Name, cancellationToken))
            {
                return CategoryFailures.NameTaken;
            }

            var category = Category.Create(command.HouseholdId, command.Kind, command.Name, parent);
            category.ChangeAppearance(command.Color, command.Icon);
            categories.Add(category);
            return category.Id.Value;
        }
    }
}

internal static class CategoryFailures
{
    public static readonly Failure NameTaken = Failure.Conflict("category.name.taken", "An active category with this name already exists.");
}
