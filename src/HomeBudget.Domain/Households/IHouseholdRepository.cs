using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Households;

public interface IHouseholdRepository
{
    /// <summary>Loads the household together with its members.</summary>
    Task<Household?> FindAsync(HouseholdId id, CancellationToken cancellationToken = default);

    void Add(Household household);
}
