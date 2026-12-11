using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Categories;

public static class UpdateCategory
{
    public sealed record Command(HouseholdId HouseholdId, CategoryId CategoryId, string Name, string? Color, string? Icon);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Required(command.Name, Category.NameMaxLength, "category.name.invalid", "Category name")
            .MaxLength(command.Icon, Category.IconMaxLength, "category.icon.invalid", "Icon");
    }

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
            var renamed = !string.Equals(category.Name, command.Name.Trim(), StringComparison.Ordinal);
            if (renamed && await categories.NameExistsAsync(command.HouseholdId, category.Kind, command.Name, cancellationToken))
            {
                return CategoryFailures.NameTaken;
            }

            category.Rename(command.Name);
            category.ChangeAppearance(command.Color, command.Icon);
            return Unit.Value;
        }
    }
}
