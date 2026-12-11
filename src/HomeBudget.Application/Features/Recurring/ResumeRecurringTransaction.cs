using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Features.Transactions;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Resumes a paused template; occurrences missed during the pause are skipped.</summary>
public static class ResumeRecurringTransaction
{
    public sealed record Command(HouseholdId HouseholdId, RecurringTransactionId RecurringTransactionId);

    internal sealed class Handler(RecurringAccess access, ICategoryRepository categories, TimeProvider timeProvider)
        : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var found = await access.AuthorizeAsync(command.HouseholdId, command.RecurringTransactionId, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            var template = found.Value;
            if (await categories.FindAsync(template.CategoryId, cancellationToken) is { IsArchived: true })
            {
                return Failure.Conflict("recurring.category.archived", "The template's category is archived; choose another category first.");
            }

            template.Resume(timeProvider.Today());
            return Unit.Value;
        }
    }
}
