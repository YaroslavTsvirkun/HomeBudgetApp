using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Api.Features.Transactions;

public static class UpdateTransaction
{
    public sealed record Request(
        Guid CategoryId, decimal Amount, string Currency, DateOnly OccurredOn, string? Note,
        string? Source, string? Payee, PaymentMethod? PaymentMethod);

    public sealed record Command(HouseholdId HouseholdId, TransactionId TransactionId, Request Changes) : ICommand<Unit>;

    internal sealed class Handler(
        IHouseholdAccess access,
        ICategoryRepository categories,
        ITransactionRepository transactions,
        IUnitOfWork unitOfWork) : ICommandHandler<Command, Unit>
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

            var changes = command.Changes;
            if (transaction.CategoryId.Value != changes.CategoryId)
            {
                var category = await categories.FindAsync(CategoryId.From(changes.CategoryId), cancellationToken);
                if (category is null)
                {
                    return Error.NotFound("category.not_found", "Category not found.");
                }

                transaction.ChangeCategory(category);
            }

            transaction.ChangeAmount(Money.Create(changes.Amount, changes.Currency));
            transaction.ChangeDate(changes.OccurredOn);
            transaction.ChangeNote(changes.Note);

            switch (transaction)
            {
                case Income income:
                    income.ChangeSource(changes.Source);
                    break;
                case Expense expense:
                    expense.ChangePayment(changes.Payee, changes.PaymentMethod ?? expense.PaymentMethod);
                    break;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPut("/households/{householdId:guid}/transactions/{transactionId:guid}",
                    async (Guid householdId, Guid transactionId, Request r, ICommandHandler<Command, Unit> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(new Command(HouseholdId.From(householdId), TransactionId.From(transactionId), r), ct)).ToHttpResult())
                .WithTags("Transactions");
    }
}
