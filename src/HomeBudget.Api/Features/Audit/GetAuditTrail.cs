using System.Text.Json;
using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Auditing;
using HomeBudget.Infrastructure.Persistence;
using HomeBudget.Infrastructure.Security.Pqc;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Api.Features.Audit;

/// <summary>Who changed what and when, with ML-DSA signature verification of every entry.</summary>
public static class GetAuditTrail
{
    public const int MaxPageSize = 200;

    public sealed record Query(HouseholdId HouseholdId, Guid? EntityId, int Take) : IQuery<IReadOnlyList<Response>>;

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

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access, IAuditSigner signer)
        : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Error!;
            }

            var entries = store.AuditEntries.Where(a => a.HouseholdId == query.HouseholdId);
            if (query.EntityId is { } entityId)
            {
                entries = entries.Where(a => a.EntityId == entityId);
            }

            var page = await entries
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(Math.Clamp(query.Take, 1, MaxPageSize))
                .ToListAsync(cancellationToken);

            var result = page
                .Select(a => new Response(
                    a.Id.Value,
                    a.OccurredAtUtc,
                    a.ActorId?.Value,
                    a.EntityType,
                    a.EntityId,
                    a.Action,
                    JsonSerializer.Deserialize<JsonElement>(a.Changes),
                    a.SignatureAlgorithm,
                    a.SignatureAlgorithm == signer.Algorithm && signer.Verify(a.GetSigningPayload(), a.Signature)))
                .ToList();

            return Result<IReadOnlyList<Response>>.Success(result);
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/households/{householdId:guid}/audit",
                    async (Guid householdId, Guid? entityId, int? take,
                        IQueryHandler<Query, IReadOnlyList<Response>> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(new Query(HouseholdId.From(householdId), entityId, take ?? 50), ct)).ToHttpResult())
                .WithTags("Audit");
    }
}
