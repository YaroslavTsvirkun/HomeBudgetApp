using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>Спільне подання транзакції для списку й окремого запиту: з назвою категорії та іменем автора.</summary>
internal static class TransactionProjection
{
    public static IQueryable<TransactionRow> WithDetails(this IQueryable<Transaction> transactions, IBudgetReadStore store) =>
        transactions
            .Join(store.Categories, t => t.CategoryId, c => c.Id, (t, c) => new TransactionRow { Transaction = t, Category = c })
            .Join(store.Users, row => row.Transaction.RecordedById, u => u.Id, (row, u) => new TransactionRow
            {
                Transaction = row.Transaction,
                Category = row.Category,
                RecordedBy = u,
            });

    public static IQueryable<ListTransactions.Item> ToItems(this IQueryable<TransactionRow> rows) =>
        rows.Select(row => new ListTransactions.Item(
            row.Transaction.Id.Value,
            row.Category.Kind,
            row.Category.Id.Value,
            row.Category.Name,
            row.Transaction.Amount.Amount,
            row.Transaction.Amount.Currency,
            row.Transaction.OccurredOn,
            row.Transaction.Note,
            row.Transaction is Income ? ((Income)row.Transaction).Source : ((Expense)row.Transaction).Payee,
            row.Transaction is Expense ? ((Expense)row.Transaction).PaymentMethod : null,
            row.Transaction.RecurringTransactionId.HasValue ? row.Transaction.RecurringTransactionId.Value.Value : null,
            row.RecordedBy!.Id.Value,
            row.RecordedBy.DisplayName,
            row.Transaction.CreatedAtUtc,
            row.Transaction.ModifiedById.HasValue ? row.Transaction.ModifiedById.Value.Value : null,
            row.Transaction.ModifiedAtUtc,
            row.Transaction.IsDeleted,
            row.Transaction.DeletedAtUtc));
}

/// <summary>Проміжний рядок з'єднання (іменований тип замість анонімного чи кортежу).</summary>
internal sealed class TransactionRow
{
    public required Transaction Transaction { get; init; }

    public required Domain.Categories.Category Category { get; init; }

    public Domain.Users.User? RecordedBy { get; init; }
}
