using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;

namespace HomeBudget.Domain.Tests;

public sealed class HouseholdTests
{
    private readonly UserId _owner = UserId.New();
    private readonly UserId _member = UserId.New();

    [Fact]
    public void CreatorBecomesTheOnlyOwnerAndCurrencyIsNormalized()
    {
        var household = Household.Create("  Сім'я ", " uah ", _owner, TestData.Now);

        Assert.Equal("Сім'я", household.Name);
        Assert.Equal("UAH", household.BaseCurrency);
        var owner = Assert.Single(household.Members);
        Assert.Equal(_owner, owner.UserId);
        Assert.Equal(HouseholdRole.Owner, owner.Role);
    }

    [Theory]
    [InlineData(HouseholdRole.Owner, true, true, true)]
    [InlineData(HouseholdRole.Member, true, true, false)]
    [InlineData(HouseholdRole.Viewer, true, false, false)]
    public void RoleDefinesAccess(HouseholdRole role, bool read, bool write, bool manage)
    {
        var household = TestData.Household(_owner);
        household.AddMember(_member, role, TestData.Now);

        Assert.Equal(read, household.CanRead(_member));
        Assert.Equal(write, household.CanWrite(_member));
        Assert.Equal(manage, household.CanManage(_member));
    }

    [Fact]
    public void OutsiderHasNoAccess()
    {
        var household = TestData.Household(_owner);

        Assert.False(household.CanRead(UserId.New()));
    }

    [Fact]
    public void MemberCannotBeAddedTwice()
    {
        var household = TestData.Household(_owner);
        household.AddMember(_member, HouseholdRole.Member, TestData.Now);

        var error = Assert.Throws<DomainException>(() => household.AddMember(_member, HouseholdRole.Viewer, TestData.Now));

        Assert.Equal("household.member.duplicate", error.Code);
    }

    [Fact]
    public void LastOwnerCannotBeDemotedOrRemoved()
    {
        var household = TestData.Household(_owner);

        var demote = Assert.Throws<DomainException>(() => household.ChangeMemberRole(_owner, HouseholdRole.Member));
        var remove = Assert.Throws<DomainException>(() => household.RemoveMember(_owner));

        Assert.Equal("household.owner.required", demote.Code);
        Assert.Equal("household.owner.required", remove.Code);
    }

    [Fact]
    public void OwnerCanStepDownOnceAnotherOwnerExists()
    {
        var household = TestData.Household(_owner);
        household.AddMember(_member, HouseholdRole.Owner, TestData.Now);

        household.ChangeMemberRole(_owner, HouseholdRole.Viewer);
        household.RemoveMember(_owner);

        Assert.Equal(_member, Assert.Single(household.Members).UserId);
    }

    [Fact]
    public void UnknownMemberIsReported()
    {
        var household = TestData.Household(_owner);

        var error = Assert.Throws<DomainException>(() => household.RemoveMember(_member));

        Assert.Equal("household.member.not_found", error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void NameIsRequired(string name)
    {
        var household = TestData.Household(_owner);

        var error = Assert.Throws<DomainException>(() => household.Rename(name));

        Assert.Equal("household.name.invalid", error.Code);
    }
}
