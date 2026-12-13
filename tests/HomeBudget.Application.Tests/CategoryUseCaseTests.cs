using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Categories;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Tests;

public sealed class CategoryUseCaseTests
{
    private readonly HouseholdFixture _fixture = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OwnerCreatesASubcategoryWithAppearance()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");

        var result = await Create(new CreateCategory.Command(_fixture.Household.Id, "Овочі", CategoryKind.Expense, groceries.Id, "#00aa00", "🥕"));

        Assert.True(result.IsSuccess);
        var created = Assert.Single(_fixture.Categories.Items, c => c.Id.Value == result.Value);
        Assert.Equal(groceries.Id, created.ParentId);
        Assert.Equal("#00AA00", created.Color);
    }

    [Fact]
    public async Task ActiveCategoryNameMustBeUniqueWithinKind()
    {
        _fixture.AddCategory(CategoryKind.Expense, "Продукти");

        var duplicate = await Create(new CreateCategory.Command(_fixture.Household.Id, "Продукти", CategoryKind.Expense, null, null, null));
        var otherKind = await Create(new CreateCategory.Command(_fixture.Household.Id, "Продукти", CategoryKind.Income, null, null, null));

        Assert.Equal("category.name.taken", duplicate.Failure!.Code);
        Assert.True(otherKind.IsSuccess);
    }

    [Fact]
    public async Task ParentFromAnotherHouseholdIsNotFound()
    {
        var foreign = Category.Create(HouseholdId.New(), CategoryKind.Expense, "Чуже");
        _fixture.Categories.Add(foreign);

        var result = await Create(new CreateCategory.Command(_fixture.Household.Id, "Овочі", CategoryKind.Expense, foreign.Id, null, null));

        Assert.Equal("category.parent.not_found", result.Failure!.Code);
    }

    [Theory]
    [InlineData(nameof(HouseholdFixture.Member), FailureKind.Forbidden)]
    [InlineData(nameof(HouseholdFixture.Viewer), FailureKind.Forbidden)]
    [InlineData("Outsider", FailureKind.NotFound)]
    public async Task OnlyOwnersManageCategories(string actor, FailureKind expected)
    {
        _fixture.ActingAs(actor switch
        {
            nameof(HouseholdFixture.Member) => _fixture.Member,
            nameof(HouseholdFixture.Viewer) => _fixture.Viewer,
            _ => UserId.New(),
        });

        var result = await Create(new CreateCategory.Command(_fixture.Household.Id, "Кафе", CategoryKind.Expense, null, null, null));

        Assert.Equal(expected, result.Failure!.Kind);
        Assert.Empty(_fixture.Categories.Items);
    }

    [Fact]
    public void NameAndKindAreValidatedBeforeTheHandler()
    {
        var failures = new CreateCategory.Validator().Validate(
            new CreateCategory.Command(_fixture.Household.Id, " ", (CategoryKind)42, null, null, new string('x', Category.IconMaxLength + 1)));

        Assert.Equal(["category.name.invalid", "category.kind.invalid", "category.icon.invalid"], failures.Select(f => f.Code));
    }

    [Fact]
    public async Task ArchivingAParentArchivesItsChildren()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");
        var vegetables = _fixture.AddCategory(CategoryKind.Expense, "Овочі", groceries);

        var result = await new ArchiveCategory.Handler(_fixture.Access, _fixture.Categories)
            .HandleAsync(new ArchiveCategory.Command(_fixture.Household.Id, groceries.Id), Ct);

        Assert.True(result.IsSuccess);
        Assert.True(groceries.IsArchived);
        Assert.True(vegetables.IsArchived);
    }

    [Fact]
    public async Task ChildCannotBeRestoredBeforeItsParent()
    {
        var groceries = _fixture.AddCategory(CategoryKind.Expense, "Продукти");
        var vegetables = _fixture.AddCategory(CategoryKind.Expense, "Овочі", groceries);
        groceries.Archive();
        vegetables.Archive();

        var child = await Restore(vegetables.Id);
        var parent = await Restore(groceries.Id);

        Assert.Equal("category.parent.archived", child.Failure!.Code);
        Assert.True(parent.IsSuccess);
        Assert.False(groceries.IsArchived);
    }

    [Fact]
    public async Task RestoringConflictsWithANewCategoryOfTheSameName()
    {
        var old = _fixture.AddCategory(CategoryKind.Expense, "Кафе");
        old.Archive();
        _fixture.AddCategory(CategoryKind.Expense, "Кафе");

        var result = await Restore(old.Id);

        Assert.Equal("category.name.taken", result.Failure!.Code);
        Assert.True(old.IsArchived);
    }

    [Fact]
    public async Task RenameChangesNameAndAppearance()
    {
        var cafe = _fixture.AddCategory(CategoryKind.Expense, "Кафе");

        var result = await new UpdateCategory.Handler(_fixture.Access, _fixture.Categories)
            .HandleAsync(new UpdateCategory.Command(_fixture.Household.Id, cafe.Id, "Ресторани", "#112233", null), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ресторани", cafe.Name);
        Assert.Equal("#112233", cafe.Color);
    }

    private Task<Result<Guid>> Create(CreateCategory.Command command) =>
        new CreateCategory.Handler(_fixture.Access, _fixture.Categories).HandleAsync(command, Ct);

    private Task<Result<Unit>> Restore(CategoryId id) =>
        new RestoreCategory.Handler(_fixture.Access, _fixture.Categories).HandleAsync(new RestoreCategory.Command(_fixture.Household.Id, id), Ct);
}
