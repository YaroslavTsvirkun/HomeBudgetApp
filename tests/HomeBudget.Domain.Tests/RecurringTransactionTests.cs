using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Domain.Tests;

public sealed class RecurrenceScheduleTests
{
    [Fact]
    public void MonthlyOccurrencesDoNotDriftAfterShortMonths()
    {
        var schedule = RecurrenceSchedule.Create(RecurrenceFrequency.Monthly, 1, new DateOnly(2027, 1, 31));

        Assert.Equal(new DateOnly(2027, 2, 28), schedule.OccurrenceAt(1));
        Assert.Equal(new DateOnly(2027, 3, 31), schedule.OccurrenceAt(2));
    }

    [Fact]
    public void WeeklyIntervalIsInWeeks()
    {
        var schedule = RecurrenceSchedule.Create(RecurrenceFrequency.Weekly, 2, new DateOnly(2027, 1, 1));

        Assert.Equal(new DateOnly(2027, 1, 29), schedule.OccurrenceAt(2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void RejectsIntervalOutOfRange(int interval) =>
        Assert.Throws<DomainException>(() => RecurrenceSchedule.Create(RecurrenceFrequency.Daily, interval, new DateOnly(2027, 1, 1)));

    [Fact]
    public void RejectsEndBeforeStart() =>
        Assert.Throws<DomainException>(() =>
            RecurrenceSchedule.Create(RecurrenceFrequency.Daily, 1, new DateOnly(2027, 1, 2), new DateOnly(2027, 1, 1)));

    [Fact]
    public void YearlyPaymentCostsATwelfthPerMonth()
    {
        var schedule = RecurrenceSchedule.Create(RecurrenceFrequency.Yearly, 1, new DateOnly(2027, 1, 1));

        Assert.Equal(1m / 12m, schedule.OccurrencesPerMonth);
    }
}

public sealed class RecurringTransactionTests
{
    private readonly HouseholdId _householdId = HouseholdId.New();
    private readonly UserId _owner = UserId.New();

    [Fact]
    public void GeneratesEveryDueOccurrenceLinkedToTheTemplate()
    {
        var category = TestData.Expense(_householdId, "Підписки");
        var template = Monthly(category, new DateOnly(2026, 10, 5));

        var generated = template.GenerateDue(category, new DateOnly(2026, 12, 11));

        Assert.Equal([new DateOnly(2026, 10, 5), new DateOnly(2026, 11, 5), new DateOnly(2026, 12, 5)], generated.Select(t => t.OccurredOn));
        Assert.All(generated, t => Assert.Equal(template.Id, t.RecurringTransactionId));
        Assert.All(generated, t => Assert.IsType<Expense>(t));
        Assert.Equal(new DateOnly(2027, 1, 5), template.NextOccurrenceOn);
        Assert.Equal(3, template.OccurrenceCount);
        Assert.False(template.IsDue(new DateOnly(2026, 12, 11)));
    }

    [Fact]
    public void GenerationIsRepeatableWithoutDuplicates()
    {
        var category = TestData.Expense(_householdId);
        var template = Monthly(category, new DateOnly(2026, 12, 1));
        var today = new DateOnly(2026, 12, 11);

        template.GenerateDue(category, today);

        Assert.Empty(template.GenerateDue(category, today));
    }

    [Fact]
    public void IncomeTemplateProducesIncomes()
    {
        var category = TestData.Income(_householdId);
        var template = Monthly(category, new DateOnly(2026, 12, 1));

        var generated = template.GenerateDue(category, new DateOnly(2026, 12, 1));

        Assert.IsType<Income>(Assert.Single(generated));
    }

    [Fact]
    public void StopsAfterTheEndDate()
    {
        var category = TestData.Expense(_householdId);
        var schedule = RecurrenceSchedule.Create(RecurrenceFrequency.Monthly, 1, new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 31));
        var template = RecurringTransaction.Create(_householdId, category, Money.Create(100m, "UAH"), schedule, _owner);

        var generated = template.GenerateDue(category, new DateOnly(2026, 12, 11));

        Assert.Equal(2, generated.Count);
        Assert.True(template.IsCompleted);
    }

    [Fact]
    public void PausedTemplateGeneratesNothingAndResumeSkipsMissedOccurrences()
    {
        var category = TestData.Expense(_householdId);
        var template = Monthly(category, new DateOnly(2026, 9, 1));
        template.Pause();

        Assert.Empty(template.GenerateDue(category, new DateOnly(2026, 12, 11)));

        template.Resume(new DateOnly(2026, 12, 11));

        Assert.False(template.IsPaused);
        Assert.Equal(new DateOnly(2027, 1, 1), template.NextOccurrenceOn);
    }

    [Fact]
    public void RejectsAnotherCategory()
    {
        var category = TestData.Expense(_householdId);
        var template = Monthly(category, new DateOnly(2026, 12, 1));

        Assert.Throws<DomainException>(() => template.GenerateDue(TestData.Expense(_householdId, "Інше"), new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void PaymentMethodIsKeptOnlyForExpenses()
    {
        var schedule = RecurrenceSchedule.Create(RecurrenceFrequency.Monthly, 1, new DateOnly(2026, 12, 1));

        var income = RecurringTransaction.Create(
            _householdId, TestData.Income(_householdId), Money.Create(100m, "UAH"), schedule, _owner, paymentMethod: PaymentMethod.Card);
        var expense = RecurringTransaction.Create(
            _householdId, TestData.Expense(_householdId), Money.Create(100m, "UAH"), schedule, _owner);

        Assert.Null(income.PaymentMethod);
        Assert.Equal(PaymentMethod.Other, expense.PaymentMethod);
    }


    [Fact]
    public void OnlyOwnerOfTheTemplateOrHouseholdOwnerManagesIt()
    {
        var template = Monthly(TestData.Expense(_householdId), new DateOnly(2026, 12, 1));

        Assert.True(template.CanBeManagedBy(_owner, isHouseholdOwner: false));
        Assert.True(template.CanBeManagedBy(UserId.New(), isHouseholdOwner: true));
        Assert.False(template.CanBeManagedBy(UserId.New(), isHouseholdOwner: false));
    }

    private RecurringTransaction Monthly(Category category, DateOnly startsOn) => RecurringTransaction.Create(
        _householdId,
        category,
        Money.Create(199m, "UAH"),
        RecurrenceSchedule.Create(RecurrenceFrequency.Monthly, 1, startsOn),
        _owner);
}
