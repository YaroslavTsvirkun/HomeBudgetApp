using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Api.Features.Transactions;

public static class RecordExpense
{
    public sealed record Request(
        Guid CategoryId, decimal Amount, string? Currency, DateOnly OccurredOn,
        PaymentMethod PaymentMethod, string? Note, string? Payee);

    public sealed record Command(
        HouseholdId HouseholdId, CategoryId CategoryId, decimal Amount, string? Currency, DateOnly OccurredOn,
        PaymentMethod PaymentMethod, string? Note, string? Payee) : ICommand<Guid>;

    internal sealed class Handler(
        IHouseholdAccess access,
        ICategoryRepository categories,
        ITransactionRepository transactions,
        IUnitOfWork unitOfWork) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Write, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Error!;
            }

            var category = await categories.FindAsync(command.CategoryId, cancellationToken);
            if (category is null)
            {
                return Error.NotFound("category.not_found", "Category not found.");
            }

            var (household, userId) = context.Value;
            var expense = Expense.Record(
                household.Id,
                category,
                Money.Create(command.Amount, command.Currency ?? household.BaseCurrency),
                command.OccurredOn,
                userId,
                command.PaymentMethod,
                command.Note,
                command.Payee);

            transactions.Add(expense);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return expense.Id.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/households/{householdId:guid}/expenses",
                    async (Guid householdId, Request r, ICommandHandler<Command, Guid> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(
                            new Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency,
                                r.OccurredOn, r.PaymentMethod, r.Note, r.Payee),
                            ct)).ToHttpResult(id => TypedResults.Created($"/api/households/{householdId}/transactions/{id}", new { id })))
                .WithTags("Transactions");
    }
}
