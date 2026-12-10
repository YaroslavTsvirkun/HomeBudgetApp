namespace HomeBudget.Domain.Households;

public enum HouseholdRole
{
    /// <summary>Can only view data.</summary>
    Viewer = 0,

    /// <summary>Can record incomes and expenses.</summary>
    Member = 1,

    /// <summary>Full control, including members and categories.</summary>
    Owner = 2,
}
