using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Recurring;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Deletes the template; transactions generated earlier remain in the history.</summary>
public static class DeleteRecurringTransaction
{
    public sealed record Command(HouseholdId HouseholdId, RecurringTransactionId RecurringTransactionId);

    internal sealed class Handler(RecurringAccess access, IRecurringTransactionRepository templates) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var found = await access.AuthorizeAsync(command.HouseholdId, command.RecurringTransactionId, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            templates.Remove(found.Value);
            return Unit.Value;
        }
    }
}
