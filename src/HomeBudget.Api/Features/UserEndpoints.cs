using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Users;

namespace HomeBudget.Api.Features;

internal sealed class UserEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/users").WithTags("Users");

        users.MapPost("/", async (RegisterUser.Command command, ICommandHandler<RegisterUser.Command, Guid> handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).ToCreated(_ => "/api/users/me"))
            .AllowAnonymous()
            .WithName(nameof(RegisterUser));

        users.MapGet("/me", async (IQueryHandler<GetCurrentUser.Query, GetCurrentUser.Response> handler, CancellationToken ct) =>
            (await handler.HandleAsync(new GetCurrentUser.Query(), ct)).ToHttpResult());
    }
}
