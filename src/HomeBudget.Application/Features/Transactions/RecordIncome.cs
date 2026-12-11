using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

public static class RecordIncome
{
    public sealed record Command(
        HouseholdId HouseholdId, CategoryId CategoryId, decimal Amount, string? Currency,
        DateOnly OccurredOn, string? Note, string? Source);

    internal sealed class Validator(TimeProvider timeProvider) : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Transaction(command.Amount, command.Currency, command.OccurredOn, command.Note, timeProvider.Today())
            .MaxLength(command.Source, Income.SourceMaxLength, "income.source.invalid", "Source");
    }

    internal sealed class Handler(IHouseholdAccess access, ICategoryRepository categories, ITransactionRepository transactions)
        : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Write, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var category = await categories.FindInHouseholdAsync(command.HouseholdId, command.CategoryId, cancellationToken);
            if (!category.IsSuccess)
            {
                return category.Failure!;
            }

            var household = context.Value.Household;

            var income = Income.Record(
                household.Id,
                category.Value,
                Money.Create(command.Amount, command.Currency ?? household.BaseCurrency),
                command.OccurredOn,
                context.Value.UserId,
                command.Note,
                command.Source);

            transactions.Add(income);
            return income.Id.Value;
        }
    }
}
