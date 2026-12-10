using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Households;

/// <summary>
/// Membership of a user in a household. Part of the <see cref="Household"/> aggregate.
/// </summary>
public sealed class HouseholdMember
{
    internal HouseholdMember(HouseholdId householdId, UserId userId, HouseholdRole role, DateTimeOffset joinedAtUtc)
    {
        HouseholdId = householdId;
        UserId = userId;
        Role = role;
        JoinedAtUtc = joinedAtUtc;
    }

    public HouseholdId HouseholdId { get; private init; }

    public UserId UserId { get; private init; }

    public HouseholdRole Role { get; private set; }

    public DateTimeOffset JoinedAtUtc { get; private init; }

    public bool CanWrite => Role >= HouseholdRole.Member;

    public bool CanManage => Role == HouseholdRole.Owner;

    internal void ChangeRole(HouseholdRole role) => Role = role;
}
