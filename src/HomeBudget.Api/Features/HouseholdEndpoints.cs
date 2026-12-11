using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Households;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;

namespace HomeBudget.Api.Features;

internal sealed class HouseholdEndpoints : IEndpoint
{
    public sealed record RenameRequest(string Name);

    public sealed record AddMemberRequest(string Email, HouseholdRole Role);

    public sealed record ChangeRoleRequest(HouseholdRole Role);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var households = app.MapGroup("/households").WithTags("Households");

        households.MapPost("/", async (CreateHousehold.Command command, ICommandHandler<CreateHousehold.Command, Guid> handler, CancellationToken ct) =>
            (await handler.HandleAsync(command, ct)).ToCreated(id => $"/api/households/{id}"));

        households.MapGet("/", async (IQueryHandler<GetMyHouseholds.Query, IReadOnlyList<GetMyHouseholds.Response>> handler, CancellationToken ct) =>
            (await handler.HandleAsync(new GetMyHouseholds.Query(), ct)).ToHttpResult());

        households.MapPut("/{householdId:guid}",
            async (Guid householdId, RenameRequest request, ICommandHandler<RenameHousehold.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new RenameHousehold.Command(HouseholdId.From(householdId), request.Name), ct)).ToHttpResult());

        households.MapPost("/{householdId:guid}/leave",
            async (Guid householdId, ICommandHandler<LeaveHousehold.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new LeaveHousehold.Command(HouseholdId.From(householdId)), ct)).ToHttpResult());

        var members = households.MapGroup("/{householdId:guid}/members");

        members.MapGet("/",
            async (Guid householdId, IQueryHandler<ListHouseholdMembers.Query, IReadOnlyList<ListHouseholdMembers.Response>> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new ListHouseholdMembers.Query(HouseholdId.From(householdId)), ct)).ToHttpResult());

        members.MapPost("/",
            async (Guid householdId, AddMemberRequest request, ICommandHandler<AddHouseholdMember.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new AddHouseholdMember.Command(HouseholdId.From(householdId), request.Email, request.Role), ct)).ToHttpResult());

        members.MapPut("/{userId:guid}",
            async (Guid householdId, Guid userId, ChangeRoleRequest request, ICommandHandler<ChangeMemberRole.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new ChangeMemberRole.Command(HouseholdId.From(householdId), UserId.From(userId), request.Role), ct)).ToHttpResult());

        members.MapDelete("/{userId:guid}",
            async (Guid householdId, Guid userId, ICommandHandler<RemoveHouseholdMember.Command, Unit> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new RemoveHouseholdMember.Command(HouseholdId.From(householdId), UserId.From(userId)), ct)).ToHttpResult());
    }
}
