using HomeBudget.Application.Features.Audit;
using HomeBudget.Application.Features.Categories;
using HomeBudget.Application.Features.Reports;
using HomeBudget.Application.Features.Transactions;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Auditing;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HomeBudget.Infrastructure.Tests;

public sealed class MigrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task AllMigrationsAreAppliedAndMatchTheModel()
    {
        var ct = TestContext.Current.CancellationToken;
        var pending = await fixture.WithDbAsync(db => db.Database.GetPendingMigrationsAsync(ct));
        var applied = await fixture.WithDbAsync(db => db.Database.GetAppliedMigrationsAsync(ct));
        var modelChanged = await fixture.WithDbAsync(db => Task.FromResult(db.Database.HasPendingModelChanges()));

        Assert.Empty(pending);
        Assert.Contains(applied, m => m.EndsWith("_AddUserExternalSubject", StringComparison.Ordinal));
        Assert.False(modelChanged, "The model has changes without a migration: run dotnet ef migrations add.");
    }
}

public sealed class EncryptionTests(PostgresFixture fixture)
{
    [Fact]
    public async Task PersonalDataIsEncryptedAtRestAndFoundByBlindIndex()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = await Scenario.SignUpAsync(fixture, "Олена Таємна");

        var stored = await fixture.ScalarAsync(Sql.UserDisplayName, userId.Value);
        var user = await fixture.WithDbAsync(db => db.Users.FirstAsync(u => u.Id == userId, ct));
        await using var scope = fixture.Services.CreateAsyncScope();
        var byEmail = await scope.ServiceProvider.GetRequiredService<IUserRepository>().FindByEmailAsync(user.Email, ct);
        var bySubject = await scope.ServiceProvider.GetRequiredService<IUserRepository>().FindByExternalSubjectAsync(user.ExternalSubject!, ct);

        Assert.DoesNotContain("Олена", stored, StringComparison.Ordinal);
        Assert.Equal("Олена Таємна", user.DisplayName);
        Assert.Equal(userId, byEmail!.Id);
        Assert.Equal(userId, bySubject!.Id);
    }
}

public sealed class TransactionPagingTests(PostgresFixture fixture)
{
    [Fact]
    public async Task CursorWalksEveryTransactionOnceEvenWhenDatesAndTimesTie()
    {
        var scenario = await Scenario.CreateAsync(fixture);
        var day = Scenario.Today.AddDays(-3);
        var ids = new List<TransactionId>();
        for (var i = 1; i <= 7; i++)
        {
            // Однакові дата й час створення (фіксований годинник): порядок визначає лише ідентифікатор.
            ids.Add(await scenario.ExpenseAsync(i * 10m, i <= 5 ? day : day.AddDays(-1)));
        }

        var seen = new List<ListTransactions.Item>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var page = (await List(scenario, take: 3, cursor)).Value;
            seen.AddRange(page.Items);
            cursor = page.NextCursor;
            pages++;
        }
        while (cursor is not null);

        Assert.Equal(3, pages);
        Assert.Equal(ids.Select(id => id.Value).Order(), seen.Select(t => t.Id).Order());
        Assert.Equal(
            seen.OrderByDescending(t => t.OccurredOn).ThenByDescending(t => t.CreatedAtUtc).ThenByDescending(t => t.Id).Select(t => t.Id),
            seen.Select(t => t.Id));
    }

    [Fact]
    public async Task TotalsCoverTheWholeFilterAndEveryCurrencySeparately()
    {
        var scenario = await Scenario.CreateAsync(fixture);
        await scenario.ExpenseAsync(100m, Scenario.Today);
        await scenario.ExpenseAsync(50.25m, Scenario.Today);
        await scenario.ExpenseAsync(20m, Scenario.Today, "EUR");
        await scenario.IncomeAsync(1000m, Scenario.Today);

        var page = (await List(scenario, take: 1, cursor: null)).Value;

        Assert.Single(page.Items);
        Assert.NotNull(page.NextCursor);
        Assert.Equal(
            [new ListTransactions.CurrencyTotal("EUR", 0m, 20m, 1), new ListTransactions.CurrencyTotal("UAH", 1000m, 150.25m, 3)],
            page.Totals);
    }

    [Fact]
    public async Task SingleTransactionIsAvailableWithItsDetails()
    {
        var scenario = await Scenario.CreateAsync(fixture);
        var id = await scenario.ExpenseAsync(75m, Scenario.Today, payee: "Сільпо");

        var item = (await fixture.QueryAsync<GetTransaction.Query, ListTransactions.Item>(new GetTransaction.Query(scenario.Household, id))).Value;

        Assert.Equal("Продукти", item.CategoryName);
        Assert.Equal("Сільпо", item.Counterparty);
        Assert.Equal("Олена", item.RecordedByName);
    }

    private Task<Result<ListTransactions.Response>> List(Scenario scenario, int take, string? cursor, bool deleted = false) =>
        fixture.QueryAsync<ListTransactions.Query, ListTransactions.Response>(
            new ListTransactions.Query(scenario.Household, null, null, null, null, deleted, take, cursor));
}

public sealed class SoftDeleteTests(PostgresFixture fixture)
{
    [Fact]
    public async Task DeletedTransactionLeavesListsAndReportsButStaysRestorable()
    {
        var scenario = await Scenario.CreateAsync(fixture);
        await scenario.ExpenseAsync(100m, Scenario.Today);
        var deleted = await scenario.ExpenseAsync(40m, Scenario.Today);

        var deletion = await fixture.SendAsync<DeleteTransaction.Command, Unit>(new DeleteTransaction.Command(scenario.Household, deleted));
        var active = (await List(scenario, deleted: false)).Value;
        var bin = (await List(scenario, deleted: true)).Value;
        var summary = (await Summary(scenario)).Value;
        var single = (await fixture.QueryAsync<GetTransaction.Query, ListTransactions.Item>(new GetTransaction.Query(scenario.Household, deleted))).Value;

        Assert.True(deletion.IsSuccess);
        Assert.DoesNotContain(active.Items, t => t.Id == deleted.Value);
        Assert.Equal(deleted.Value, Assert.Single(bin.Items).Id);
        Assert.Equal(100m, Assert.Single(summary.Balances).Expenses);
        Assert.True(single.IsDeleted);
        Assert.NotNull(single.DeletedAtUtc);

        await fixture.SendAsync<RestoreTransaction.Command, Unit>(new RestoreTransaction.Command(scenario.Household, deleted));

        Assert.Equal(2, (await List(scenario, deleted: false)).Value.Items.Count);
    }

    private Task<Result<ListTransactions.Response>> List(Scenario scenario, bool deleted) =>
        fixture.QueryAsync<ListTransactions.Query, ListTransactions.Response>(
            new ListTransactions.Query(scenario.Household, null, null, null, null, deleted, 50));

    private Task<Result<GetBudgetSummary.Response>> Summary(Scenario scenario) =>
        fixture.QueryAsync<GetBudgetSummary.Query, GetBudgetSummary.Response>(
            new GetBudgetSummary.Query(scenario.Household, Scenario.Today.AddDays(-30), Scenario.Today));
}

public sealed class ReportQueryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task SummaryAndCategoryReportAggregateInTheDatabase()
    {
        var scenario = await Scenario.CreateAsync(fixture);
        await scenario.IncomeAsync(30000m, Scenario.Today.AddDays(-2));
        await scenario.ExpenseAsync(1200m, Scenario.Today.AddDays(-1));
        await scenario.ExpenseAsync(800m, Scenario.Today);
        await scenario.ExpenseAsync(500m, Scenario.Today.AddDays(-40));
        var from = Scenario.Today.AddDays(-7);

        var summary = (await fixture.QueryAsync<GetBudgetSummary.Query, GetBudgetSummary.Response>(
            new GetBudgetSummary.Query(scenario.Household, from, Scenario.Today))).Value;
        var categories = (await fixture.QueryAsync<GetCategoryReport.Query, GetCategoryReport.Response>(
            new GetCategoryReport.Query(scenario.Household, from, Scenario.Today, CategoryKind.Expense))).Value;

        var balance = Assert.Single(summary.Balances);
        Assert.Equal(30000m, balance.Incomes);
        Assert.Equal(2000m, balance.Expenses);
        Assert.Equal(28000m, balance.Balance);
        var groceries = Assert.Single(summary.Categories, c => c.Kind == CategoryKind.Expense);
        Assert.Equal(2, groceries.Count);
        Assert.NotNull(categories);
    }
}

public sealed class AuditTests(PostgresFixture fixture)
{
    [Fact]
    public async Task ChangesAreSignedAndTamperingIsDetected()
    {
        var scenario = await Scenario.CreateAsync(fixture);
        await fixture.SendAsync<UpdateCategory.Command, Unit>(new UpdateCategory.Command(scenario.Household, scenario.Groceries, "Їжа", null, null));

        var trail = await Trail(scenario);
        var categoryEntries = trail.Where(e => e.EntityId == scenario.Groceries.Value).ToList();

        Assert.All(trail, e => Assert.True(e.SignatureValid));
        Assert.Equal(2, categoryEntries.Count);
        Assert.All(trail, e => Assert.Equal(scenario.Owner.Value, e.ActorId));

        // Журнал лише доповнюється: змінити запис не дає сама база.
        var tampered = categoryEntries[0].Id;
        var rejected = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => fixture.ExecuteAsync(Sql.TamperAuditAction, tampered));
        Assert.Equal("42501", rejected.SqlState);

        // Навіть якщо обійти тригер, підробку видає підпис ML-DSA.
        await fixture.ExecuteAsync(Sql.TamperAuditActionAsSuperuser, tampered);
        var after = (await Trail(scenario)).Single(e => e.Id == tampered);
        Assert.Equal(AuditAction.Deleted, after.Action);
        Assert.False(after.SignatureValid);
    }

    private async Task<IReadOnlyList<GetAuditTrail.Response>> Trail(Scenario scenario) =>
        (await fixture.QueryAsync<GetAuditTrail.Query, IReadOnlyList<GetAuditTrail.Response>>(
            new GetAuditTrail.Query(scenario.Household, null, 100))).Value;
}
