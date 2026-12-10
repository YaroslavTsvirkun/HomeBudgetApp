using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Categories;

public interface ICategoryRepository
{
    Task<Category?> FindAsync(CategoryId id, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(HouseholdId householdId, CategoryKind kind, string name, CancellationToken cancellationToken = default);

    void Add(Category category);
}
