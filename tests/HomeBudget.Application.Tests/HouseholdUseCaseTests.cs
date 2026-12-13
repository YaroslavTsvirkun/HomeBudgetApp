using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Households;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;

namespace HomeBudget.Application.Tests;

public sealed class HouseholdUseCaseTests
{
    private readonly HouseholdFixture _fixture = new();
    private readonly FakeUserRepository _users = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SignedInUserCreatesAHouseholdAndBecomesItsOwner()
    {
        var households = new FakeHouseholdRepository();
        var author = UserId.New();

        var result = await new CreateHousehold.Handler(households, new FakeCurrentUser(author), _fixture.Time)
            .HandleAsync(new CreateHousehold.Command("Дача", "eur"), Ct);

        var household = Assert.Single(households.Items);
        Assert.Equal(household.Id.Value, result.Value);
        Assert.Equal("EUR", household.BaseCurrency);
        Assert.Equal(HouseholdRole.Owner, household.FindMember(author)!.Role);
    }

    [Fact]
    public async Task AnonymousCallerCannotCreateAHousehold()
    {
        var result = await new CreateHousehold.Handler(new FakeHouseholdRepository(), new FakeCurrentUser(null), _fixture.Time)
            .HandleAsync(new CreateHousehold.Command("Дача", "UAH"), Ct);

        Assert.Equal(FailureKind.Unauthorized, result.Failure!.Kind);
    }

    [Fact]
    public void HouseholdNameAndCurrencyAreValidated()
    {
        var failures = new CreateHousehold.Validator().Validate(new CreateHousehold.Command("", "гривня"));

        Assert.Contains(failures, f => f.Code == "household.name.invalid");
        Assert.Contains(failures, f => f.Code == "currency.invalid");
    }

    [Fact]
    public async Task OwnerAddsARegisteredUserByEmail()
    {
        var andriy = Register("andriy@example.com");

        var result = await AddMember("  Andriy@Example.com ", HouseholdRole.Viewer);

        Assert.True(result.IsSuccess);
        Assert.Equal(HouseholdRole.Viewer, _fixture.Household.FindMember(andriy.Id)!.Role);
    }

    [Fact]
    public async Task UnknownOrDeactivatedEmailIsNotFound()
    {
        var result = await AddMember("nobody@example.com", HouseholdRole.Member);

        Assert.Equal("user.not_found", result.Failure!.Code);
    }

    [Fact]
    public async Task ExistingMemberIsAConflict()
    {
        var andriy = Register("andriy@example.com");
        _fixture.Household.AddMember(andriy.Id, HouseholdRole.Member, HouseholdFixture.Now);

        var result = await AddMember("andriy@example.com", HouseholdRole.Viewer);

        Assert.Equal("household.member.duplicate", result.Failure!.Code);
    }

    [Fact]
    public async Task MemberCannotInviteOthers()
    {
        Register("andriy@example.com");
        _fixture.ActingAs(_fixture.Member);

        var result = await AddMember("andriy@example.com", HouseholdRole.Viewer);

        Assert.Equal(FailureKind.Forbidden, result.Failure!.Kind);
    }

    [Fact]
    public async Task OwnerChangesARoleButCannotRemoveTheLastOwner()
    {
        var promote = await new ChangeMemberRole.Handler(_fixture.Access)
            .HandleAsync(new ChangeMemberRole.Command(_fixture.Household.Id, _fixture.Viewer, HouseholdRole.Member), Ct);
        var demoteSelf = () => new ChangeMemberRole.Handler(_fixture.Access)
            .HandleAsync(new ChangeMemberRole.Command(_fixture.Household.Id, _fixture.Owner, HouseholdRole.Member), Ct);

        Assert.True(promote.IsSuccess);
        Assert.Equal(HouseholdRole.Member, _fixture.Household.FindMember(_fixture.Viewer)!.Role);
        var error = await Assert.ThrowsAsync<DomainException>(demoteSelf);
        Assert.Equal("household.owner.required", error.Code);
    }

    [Fact]
    public async Task LeavingPausesTheTemplatesOfTheLeavingMember()
    {
        var rent = _fixture.AddCategory(CategoryKind.Expense, "Оренда");
        var template = RecurringTransaction.Create(
            _fixture.Household.Id, rent, Money.Create(12000m, "UAH"),
            RecurrenceSchedule.Create(RecurrenceFrequency.Monthly, 1, HouseholdFixture.Today), _fixture.Member);
        _fixture.Recurring.Add(template);
        _fixture.ActingAs(_fixture.Member);

        var result = await new LeaveHousehold.Handler(_fixture.Access, new MembershipTermination(_fixture.Recurring))
            .HandleAsync(new LeaveHousehold.Command(_fixture.Household.Id), Ct);

        Assert.True(result.IsSuccess);
        Assert.Null(_fixture.Household.FindMember(_fixture.Member));
        Assert.True(template.IsPaused);
    }

    [Fact]
    public async Task OwnerRemovesAMemberAndUnknownUsersAreNotFound()
    {
        var handler = new RemoveHouseholdMember.Handler(_fixture.Access, new MembershipTermination(_fixture.Recurring));

        var removed = await handler.HandleAsync(new RemoveHouseholdMember.Command(_fixture.Household.Id, _fixture.Viewer), Ct);
        var unknown = await handler.HandleAsync(new RemoveHouseholdMember.Command(_fixture.Household.Id, UserId.New()), Ct);

        Assert.True(removed.IsSuccess);
        Assert.Null(_fixture.Household.FindMember(_fixture.Viewer));
        Assert.Equal(FailureKind.NotFound, unknown.Failure!.Kind);
    }

    [Fact]
    public async Task OnlyOwnersRename()
    {
        _fixture.ActingAs(_fixture.Member);

        var result = await new RenameHousehold.Handler(_fixture.Access)
            .HandleAsync(new RenameHousehold.Command(_fixture.Household.Id, "Нова назва"), Ct);

        Assert.Equal(FailureKind.Forbidden, result.Failure!.Kind);
        Assert.Equal("Сім'я", _fixture.Household.Name);
    }

    private User Register(string email)
    {
        var user = User.Register("Андрій", EmailAddress.Create(email));
        _users.Add(user);
        return user;
    }

    private Task<Result<Unit>> AddMember(string email, HouseholdRole role) =>
        new AddHouseholdMember.Handler(_fixture.Access, _users, _fixture.Time)
            .HandleAsync(new AddHouseholdMember.Command(_fixture.Household.Id, email, role), Ct);
}
