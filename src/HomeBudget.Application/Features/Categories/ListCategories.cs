using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Categories;

public static class ListCategories
{
    public sealed record Query(HouseholdId HouseholdId, CategoryKind? Kind, bool IncludeArchived);

    public sealed record Response(Guid Id, string Name, CategoryKind Kind, Guid? ParentId, string? Color, string? Icon, bool IsArchived);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var categories = store.Categories.Where(c => c.HouseholdId == query.HouseholdId);
            if (query.Kind is { } kind)
            {
                categories = categories.Where(c => c.Kind == kind);
            }

            if (!query.IncludeArchived)
            {
                categories = categories.Where(c => !c.IsArchived);
            }

            var result = await categories
                .OrderBy(c => c.Kind).ThenBy(c => c.Name)
                .Select(c => new Response(
                    c.Id.Value, c.Name, c.Kind,
                    c.ParentId.HasValue ? c.ParentId.Value.Value : null,
                    c.Color, c.Icon, c.IsArchived))
                .ToListAsync(cancellationToken);

            return Result.Success<IReadOnlyList<Response>>(result);
        }
    }
}
