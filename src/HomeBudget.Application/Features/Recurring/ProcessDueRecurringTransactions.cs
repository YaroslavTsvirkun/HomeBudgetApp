using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Application.Features.Transactions;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>
/// Generates the transactions of every due template. Runs periodically for all households (system process,
/// <see cref="Command.HouseholdId"/> = <c>null</c>) or on demand for one household. Templates whose category
/// has been archived are paused instead of failing the whole run.
/// </summary>
public static class ProcessDueRecurringTransactions
{
    public sealed record Command(HouseholdId? HouseholdId);

    public sealed record Response(int TemplatesProcessed, int TransactionsCreated, int TemplatesPaused);

    internal sealed class Handler(
        IHouseholdAccess access,
        ICurrentUser currentUser,
        IRecurringTransactionRepository templates,
        ICategoryRepository categories,
        ITransactionRepository transactions,
        TimeProvider timeProvider) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            if (command.HouseholdId is { } householdId)
            {
                var context = await access.AuthorizeAsync(householdId, HouseholdAccessLevel.Write, cancellationToken);
                if (!context.IsSuccess)
                {
                    return context.Failure!;
                }
            }
            else if (currentUser.Id is not null)
            {
                // Processing every household at once is reserved for the system scheduler.
                return Failure.Forbidden("Only the system scheduler can process all households.");
            }

            var today = timeProvider.Today();
            var due = await templates.ListDueAsync(today, command.HouseholdId, cancellationToken);
            var categoryIds = due.Select(t => t.CategoryId).Distinct().ToList();
            var categoriesById = (await categories.ListAsync(categoryIds, cancellationToken)).ToDictionary(c => c.Id);

            var created = 0;
            var paused = 0;
            foreach (var template in due)
            {
                if (!categoriesById.TryGetValue(template.CategoryId, out var category) || category.IsArchived)
                {
                    template.Pause();
                    paused++;
                    continue;
                }

                foreach (var transaction in template.GenerateDue(category, today))
                {
                    transactions.Add(transaction);
                    created++;
                }
            }

            return new Response(due.Count, created, paused);
        }
    }
}
