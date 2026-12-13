using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Categories;

/// <summary>Одна категорія домогосподарства, зокрема архівна.</summary>
public static class GetCategory
{
    public sealed record Query(HouseholdId HouseholdId, CategoryId CategoryId);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, ListCategories.Response>
    {
        public async Task<Result<ListCategories.Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var category = await store.Categories
                .Where(c => c.HouseholdId == query.HouseholdId && c.Id == query.CategoryId)
                .Select(c => new ListCategories.Response(
                    c.Id.Value, c.Name, c.Kind,
                    c.ParentId.HasValue ? c.ParentId.Value.Value : null,
                    c.Color, c.Icon, c.IsArchived))
                .FirstOrDefaultAsync(cancellationToken);

            return category is null ? NotFoundFailures.Category : category;
        }
    }
}
