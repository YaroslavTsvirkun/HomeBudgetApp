using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Households;
using HomeBudget.Application.Features.Recurring;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Tests;

public sealed class RecurringUseCaseTests
{
    private readonly HouseholdFixture _fixture = new();

    [Fact]
    public async Task SchedulerGeneratesDueTransactionsForAllHouseholds()
    {
        var rent = _fixture.AddCategory(CategoryKind.Expense, "Оренда");
        AddMonthlyTemplate(rent, _fixture.Member, new DateOnly(2026, 11, 1));
        _fixture.ActingAs(null);

        var result = await Process(null);

        Assert.True(result.IsSuccess);
        Assert.Equal(new ProcessDueRecurringTransactions.Response(1, 2, 0), result.Value);
        Assert.Equal(2, _fixture.Transactions.Items.Count);
        Assert.All(_fixture.Transactions.Items, t => Assert.Equal(_fixture.Member, t.RecordedById));
    }

    [Fact]
    public async Task TemplatesOfArchivedCategoriesArePaused()
    {
        var gym = _fixture.AddCategory(CategoryKind.Expense, "Спортзал");
        var template = AddMonthlyTemplate(gym, _fixture.Owner, new DateOnly(2026, 12, 1));
        gym.Archive();
        _fixture.ActingAs(null);

        var result = await Process(null);

        Assert.Equal(1, result.Value.TemplatesPaused);
        Assert.True(template.IsPaused);
        Assert.Empty(_fixture.Transactions.Items);
    }

    [Fact]
    public async Task UsersCannotProcessEveryHousehold()
    {
        var result = await Process(null);

        Assert.Equal(FailureKind.Forbidden, result.Failure!.Kind);
    }

    [Fact]
    public async Task ViewerCannotProcessTheirHousehold()
    {
        _fixture.ActingAs(_fixture.Viewer);

        var result = await Process(_fixture.Household.Id);

        Assert.Equal(FailureKind.Forbidden, result.Failure!.Kind);
    }

    [Fact]
    public async Task RemovingAMemberPausesTheirTemplates()
    {
        var rent = _fixture.AddCategory(CategoryKind.Expense, "Оренда");
        var membersTemplate = AddMonthlyTemplate(rent, _fixture.Member, new DateOnly(2027, 1, 1));
        var ownersTemplate = AddMonthlyTemplate(rent, _fixture.Owner, new DateOnly(2027, 1, 1));
        var handler = new RemoveHouseholdMember.Handler(_fixture.Access, new MembershipTermination(_fixture.Recurring));

        var result = await handler.HandleAsync(
            new RemoveHouseholdMember.Command(_fixture.Household.Id, _fixture.Member), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Null(_fixture.Household.FindMember(_fixture.Member));
        Assert.True(membersTemplate.IsPaused);
        Assert.False(ownersTemplate.IsPaused);
    }

    [Fact]
    public async Task MembersManageOnlyTheirOwnTemplates()
    {
        var rent = _fixture.AddCategory(CategoryKind.Expense, "Оренда");
        var ownersTemplate = AddMonthlyTemplate(rent, _fixture.Owner, new DateOnly(2027, 1, 1));
        _fixture.ActingAs(_fixture.Member);
        var handler = new PauseRecurringTransaction.Handler(new RecurringAccess(_fixture.Access, _fixture.Recurring));

        var result = await handler.HandleAsync(
            new PauseRecurringTransaction.Command(_fixture.Household.Id, ownersTemplate.Id), TestContext.Current.CancellationToken);

        Assert.Equal(FailureKind.Forbidden, result.Failure!.Kind);
        Assert.False(ownersTemplate.IsPaused);
    }

    [Fact]
    public void BackfillIsLimitedToOneYear()
    {
        var validator = new CreateRecurringTransaction.Validator(_fixture.Time);
        var command = new CreateRecurringTransaction.Command(
            _fixture.Household.Id, CategoryId.New(), 100m, null, RecurrenceFrequency.Monthly, 1,
            HouseholdFixture.Today.AddMonths(-13), null, null, null, null);

        var failures = validator.Validate(command);

        Assert.Contains(failures, f => f.Code == "recurrence.start.invalid");
    }

    private RecurringTransaction AddMonthlyTemplate(Category category, UserId owner, DateOnly startsOn)
    {
        var template = RecurringTransaction.Create(
            _fixture.Household.Id,
            category,
            Money.Create(12000m, "UAH"),
            RecurrenceSchedule.Create(RecurrenceFrequency.Monthly, 1, startsOn),
            owner);
        _fixture.Recurring.Add(template);
        return template;
    }

    private Task<Result<ProcessDueRecurringTransactions.Response>> Process(HouseholdId? householdId) =>
        new ProcessDueRecurringTransactions.Handler(
                _fixture.Access, _fixture.CurrentUser, _fixture.Recurring, _fixture.Categories, _fixture.Transactions, _fixture.Time)
            .HandleAsync(new ProcessDueRecurringTransactions.Command(householdId), TestContext.Current.CancellationToken);
}
