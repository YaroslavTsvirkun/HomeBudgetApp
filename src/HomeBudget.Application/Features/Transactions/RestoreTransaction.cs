using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>Undoes a logical delete. The restore is audited like any other change.</summary>
public static class RestoreTransaction
{
    public sealed record Command(HouseholdId HouseholdId, TransactionId TransactionId);

    internal sealed class Handler(IHouseholdAccess access, ITransactionRepository transactions) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Write, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var found = await transactions.FindInHouseholdAsync(command.HouseholdId, command.TransactionId, includeDeleted: true, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            if (!found.Value.IsDeleted)
            {
                return Failure.Conflict("transaction.not_deleted", "Transaction is not deleted.");
            }

            found.Value.Restore();
            return Unit.Value;
        }
    }
}
