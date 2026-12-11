using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Features.Recurring;

public static class PauseRecurringTransaction
{
    public sealed record Command(HouseholdId HouseholdId, RecurringTransactionId RecurringTransactionId);

    internal sealed class Handler(RecurringAccess access) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var found = await access.AuthorizeAsync(command.HouseholdId, command.RecurringTransactionId, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            found.Value.Pause();
            return Unit.Value;
        }
    }
}
