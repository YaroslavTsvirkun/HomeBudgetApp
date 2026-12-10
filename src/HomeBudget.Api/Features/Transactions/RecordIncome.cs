using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Api.Features.Transactions;

public static class RecordIncome
{
    public sealed record Request(Guid CategoryId, decimal Amount, string? Currency, DateOnly OccurredOn, string? Note, string? Source);

    public sealed record Command(
        HouseholdId HouseholdId, CategoryId CategoryId, decimal Amount, string? Currency,
        DateOnly OccurredOn, string? Note, string? Source) : ICommand<Guid>;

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
            var income = Income.Record(
                household.Id,
                category,
                Money.Create(command.Amount, command.Currency ?? household.BaseCurrency),
                command.OccurredOn,
                userId,
                command.Note,
                command.Source);

            transactions.Add(income);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return income.Id.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/households/{householdId:guid}/incomes",
                    async (Guid householdId, Request r, ICommandHandler<Command, Guid> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(
                            new Command(HouseholdId.From(householdId), CategoryId.From(r.CategoryId), r.Amount, r.Currency, r.OccurredOn, r.Note, r.Source),
                            ct)).ToHttpResult(id => TypedResults.Created($"/api/households/{householdId}/transactions/{id}", new { id })))
                .WithTags("Transactions");
    }
}
