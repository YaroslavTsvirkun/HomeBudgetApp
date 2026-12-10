using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Households;

/// <summary>
/// A shared budget (family, flat-mates, …). Aggregate root for its memberships.
/// </summary>
public sealed class Household : AuditableEntity<HouseholdId>
{
    public const int NameMaxLength = 100;

    private readonly List<HouseholdMember> _members = [];

    private Household(HouseholdId id, string name, string baseCurrency) : base(id)
    {
        Name = name;
        BaseCurrency = baseCurrency;
    }

    public string Name { get; private set; }

    /// <summary>ISO 4217 code used for summaries.</summary>
    public string BaseCurrency { get; private set; }

    public IReadOnlyCollection<HouseholdMember> Members => _members.AsReadOnly();

    public static Household Create(string name, string baseCurrency, UserId owner, DateTimeOffset now)
    {
        var household = new Household(HouseholdId.New(), ValidateName(name), Currency.Normalize(baseCurrency));
        household._members.Add(new HouseholdMember(household.Id, owner, HouseholdRole.Owner, now));
        return household;
    }

    public void Rename(string name) => Name = ValidateName(name);

    public HouseholdMember? FindMember(UserId userId) => _members.Find(m => m.UserId == userId);

    public bool CanRead(UserId userId) => FindMember(userId) is not null;

    public bool CanWrite(UserId userId) => FindMember(userId)?.CanWrite == true;

    public bool CanManage(UserId userId) => FindMember(userId)?.CanManage == true;

    public HouseholdMember AddMember(UserId userId, HouseholdRole role, DateTimeOffset now)
    {
        if (FindMember(userId) is not null)
        {
            throw new DomainException("household.member.duplicate", "User is already a member of this household.");
        }

        var member = new HouseholdMember(Id, userId, role, now);
        _members.Add(member);
        return member;
    }

    public void ChangeMemberRole(UserId userId, HouseholdRole role)
    {
        var member = FindMember(userId) ?? throw MemberNotFound();
        if (member.Role == HouseholdRole.Owner && role != HouseholdRole.Owner)
        {
            EnsureAnotherOwnerExists(userId);
        }

        member.ChangeRole(role);
    }

    public void RemoveMember(UserId userId)
    {
        var member = FindMember(userId) ?? throw MemberNotFound();
        if (member.Role == HouseholdRole.Owner)
        {
            EnsureAnotherOwnerExists(userId);
        }

        _members.Remove(member);
    }

    private void EnsureAnotherOwnerExists(UserId leaving)
    {
        if (!_members.Exists(m => m.Role == HouseholdRole.Owner && m.UserId != leaving))
        {
            throw new DomainException("household.owner.required", "A household must keep at least one owner.");
        }
    }

    private static DomainException MemberNotFound() =>
        new("household.member.not_found", "User is not a member of this household.");

    private static string ValidateName(string name) =>
        Guard.NotEmpty(name, NameMaxLength, "household.name.invalid", "Household name");
}
