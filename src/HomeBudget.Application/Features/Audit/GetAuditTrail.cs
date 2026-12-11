using System.Text.Json;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Security;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Auditing;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Audit;

/// <summary>Who changed what and when, with post-quantum signature verification of every entry.</summary>
public static class GetAuditTrail
{
    public const int MaxPageSize = 200;

    public sealed record Query(HouseholdId HouseholdId, Guid? EntityId, int Take);

    public sealed record Response(
        Guid Id,
        DateTimeOffset OccurredAtUtc,
        Guid? ActorId,
        string EntityType,
        Guid EntityId,
        AuditAction Action,
        JsonElement Changes,
        string SignatureAlgorithm,
        bool SignatureValid);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) =>
            rules.Range(query.Take, 1, MaxPageSize, "audit.take.invalid", "take");
    }

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access, IAuditSignatureVerifier verifier)
        : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var entries = store.AuditEntries.Where(a => a.HouseholdId == query.HouseholdId);
            if (query.EntityId is { } entityId)
            {
                entries = entries.Where(a => a.EntityId == entityId);
            }

            var page = await entries
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(query.Take)
                .ToListAsync(cancellationToken);

            return Result.Success<IReadOnlyList<Response>>(page.Select(ToResponse).ToList());
        }

        private Response ToResponse(AuditEntry entry) => new(
            entry.Id.Value,
            entry.OccurredAtUtc,
            entry.ActorId?.Value,
            entry.EntityType,
            entry.EntityId,
            entry.Action,
            JsonSerializer.Deserialize<JsonElement>(entry.Changes),
            entry.SignatureAlgorithm,
            entry.SignatureAlgorithm == verifier.Algorithm && verifier.Verify(entry.GetSigningPayload(), entry.Signature));
    }
}
