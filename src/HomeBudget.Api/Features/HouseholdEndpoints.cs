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

    public void MapEndpoint(ApiRoutes routes)
    {
        var households = routes.Api.MapGroup("/households").WithTags("Households");

        households.MapPost("/",
                async (CreateHousehold.Command command, ICommandHandler<CreateHousehold.Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(command, ct)).ToCreatedAtRoute(RouteNames.GetHousehold, id => new { householdId = id }))
            .WithSummary("Створити домогосподарство (автор стає власником)")
            .Produces<CreatedResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        households.MapGet("/",
                async (IQueryHandler<GetMyHouseholds.Query, IReadOnlyList<GetMyHouseholds.Response>> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetMyHouseholds.Query(), ct)).ToHttpResult())
            .WithSummary("Домогосподарства поточного користувача з його роллю")
            .Produces<IReadOnlyList<GetMyHouseholds.Response>>();

        var household = routes.Household.MapGroup("").WithTags("Households");

        household.MapGet("/",
                async (Guid householdId, IQueryHandler<GetHousehold.Query, GetMyHouseholds.Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetHousehold.Query(HouseholdId.From(householdId)), ct)).ToHttpResult())
            .WithName(RouteNames.GetHousehold)
            .WithSummary("Одне домогосподарство")
            .Produces<GetMyHouseholds.Response>();

        household.MapPut("/",
                async (Guid householdId, RenameRequest request, ICommandHandler<RenameHousehold.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new RenameHousehold.Command(HouseholdId.From(householdId), request.Name), ct)).ToHttpResult())
            .WithSummary("Перейменувати домогосподарство")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        household.MapPost("/leave",
                async (Guid householdId, ICommandHandler<LeaveHousehold.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new LeaveHousehold.Command(HouseholdId.From(householdId)), ct)).ToHttpResult())
            .WithSummary("Вийти з домогосподарства")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var members = routes.Household.MapGroup("/members").WithTags("Households");

        members.MapGet("/",
                async (Guid householdId, IQueryHandler<ListHouseholdMembers.Query, IReadOnlyList<ListHouseholdMembers.Response>> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new ListHouseholdMembers.Query(HouseholdId.From(householdId)), ct)).ToHttpResult())
            .WithSummary("Учасники домогосподарства")
            .Produces<IReadOnlyList<ListHouseholdMembers.Response>>();

        members.MapPost("/",
                async (Guid householdId, AddMemberRequest request, ICommandHandler<AddHouseholdMember.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new AddHouseholdMember.Command(HouseholdId.From(householdId), request.Email, request.Role), ct)).ToHttpResult())
            .WithSummary("Додати зареєстрованого користувача за e-mail")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        members.MapPut("/{userId:guid}",
                async (Guid householdId, Guid userId, ChangeRoleRequest request, ICommandHandler<ChangeMemberRole.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new ChangeMemberRole.Command(HouseholdId.From(householdId), UserId.From(userId), request.Role), ct)).ToHttpResult())
            .WithSummary("Змінити роль учасника")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

        members.MapDelete("/{userId:guid}",
                async (Guid householdId, Guid userId, ICommandHandler<RemoveHouseholdMember.Command, Unit> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new RemoveHouseholdMember.Command(HouseholdId.From(householdId), UserId.From(userId)), ct)).ToHttpResult())
            .WithSummary("Виключити учасника")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
