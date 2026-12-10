using System.Text.RegularExpressions;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Categories;

/// <summary>
/// Classification of incomes or expenses inside a household. Supports one level of nesting
/// (e.g. "Food" → "Groceries"). Categories are archived, never deleted, so history stays intact.
/// </summary>
public sealed partial class Category : AuditableEntity<CategoryId>, IHouseholdScoped
{
    public const int NameMaxLength = 64;
    public const int IconMaxLength = 32;

    private Category(CategoryId id, HouseholdId householdId, CategoryKind kind, string name, CategoryId? parentId)
        : base(id)
    {
        HouseholdId = householdId;
        Kind = kind;
        Name = name;
        ParentId = parentId;
    }

    public HouseholdId HouseholdId { get; private init; }

    public CategoryKind Kind { get; private init; }

    public string Name { get; private set; }

    public CategoryId? ParentId { get; private init; }

    /// <summary>Hex colour, e.g. <c>#4CAF50</c>.</summary>
    public string? Color { get; private set; }

    public string? Icon { get; private set; }

    public bool IsArchived { get; private set; }

    public static Category Create(HouseholdId householdId, CategoryKind kind, string name, Category? parent = null)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("category.kind.invalid", "Unknown category kind.");
        }

        if (parent is not null)
        {
            if (parent.HouseholdId != householdId || parent.Kind != kind)
            {
                throw new DomainException("category.parent.invalid", "Parent category must belong to the same household and kind.");
            }

            if (parent.ParentId is not null)
            {
                throw new DomainException("category.parent.depth", "Only one level of sub-categories is supported.");
            }

            parent.EnsureActive();
        }

        return new Category(CategoryId.New(), householdId, kind, ValidateName(name), parent?.Id);
    }

    public void Rename(string name)
    {
        EnsureActive();
        Name = ValidateName(name);
    }

    public void ChangeAppearance(string? color, string? icon)
    {
        EnsureActive();
        var normalizedColor = color?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(normalizedColor) && !ColorPattern().IsMatch(normalizedColor))
        {
            throw new DomainException("category.color.invalid", "Colour must be in #RRGGBB format.");
        }

        Color = string.IsNullOrEmpty(normalizedColor) ? null : normalizedColor;
        Icon = Guard.Optional(icon, IconMaxLength, "category.icon.invalid", "Icon");
    }

    public void Archive() => IsArchived = true;

    public void Restore() => IsArchived = false;

    /// <summary>Guards that new transactions may be attached to this category.</summary>
    public void EnsureAcceptsTransactions(HouseholdId householdId, CategoryKind expectedKind)
    {
        EnsureActive();
        if (HouseholdId != householdId)
        {
            throw new DomainException("category.household.mismatch", "Category belongs to another household.");
        }

        if (Kind != expectedKind)
        {
            throw new DomainException("category.kind.mismatch", $"Category '{Name}' is not an {expectedKind.ToString().ToLowerInvariant()} category.");
        }
    }

    private void EnsureActive()
    {
        if (IsArchived)
        {
            throw new DomainException("category.archived", $"Category '{Name}' is archived.");
        }
    }

    private static string ValidateName(string name) =>
        Guard.NotEmpty(name, NameMaxLength, "category.name.invalid", "Category name");

    [GeneratedRegex("^#[0-9A-F]{6}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorPattern();
}
