using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Api.Features.Transactions;

/// <summary>Soft delete: the row stays with "deleted by/at" and a signed audit entry.</summary>
public static class DeleteTransaction
{
    public sealed record Command(HouseholdId HouseholdId, TransactionId TransactionId) : ICommand<Unit>;

    internal sealed class Handler(IHouseholdAccess access, ITransactionRepository transactions, IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Write, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Error!;
            }

            var transaction = await transactions.FindAsync(command.TransactionId, cancellationToken);
            if (transaction is null || transaction.HouseholdId != command.HouseholdId)
            {
                return Error.NotFound("transaction.not_found", "Transaction not found.");
            }

            transactions.Remove(transaction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapDelete("/households/{householdId:guid}/transactions/{transactionId:guid}",
                    async (Guid householdId, Guid transactionId, ICommandHandler<Command, Unit> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(new Command(HouseholdId.From(householdId), TransactionId.From(transactionId)), ct)).ToHttpResult())
                .WithTags("Transactions");
    }
}
