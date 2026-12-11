using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>Logical delete: the persistence layer records who deleted the transaction and when.</summary>
public static class DeleteTransaction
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

            var found = await transactions.FindInHouseholdAsync(command.HouseholdId, command.TransactionId, includeDeleted: false, cancellationToken);
            if (!found.IsSuccess)
            {
                return found.Failure!;
            }

            transactions.Remove(found.Value);
            return Unit.Value;
        }
    }
}
