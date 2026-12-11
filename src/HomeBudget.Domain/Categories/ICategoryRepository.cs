using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Categories;

public interface ICategoryRepository
{
    Task<Category?> FindAsync(CategoryId id, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(HouseholdId householdId, CategoryKind kind, string name, CancellationToken cancellationToken = default);

    /// <summary>Loads several categories at once (e.g. for recurring templates).</summary>
    Task<IReadOnlyList<Category>> ListAsync(IReadOnlyCollection<CategoryId> ids, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> ListChildrenAsync(CategoryId parentId, CancellationToken cancellationToken = default);

    void Add(Category category);


}
