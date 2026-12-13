using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Users;

namespace HomeBudget.Api.Features;

/// <summary>Реєстрація й вхід відбуваються в провайдері OpenID Connect; API лише повертає профіль поточного користувача.</summary>
internal sealed class UserEndpoints : IEndpoint
{
    public void MapEndpoint(ApiRoutes routes)
    {
        routes.Api.MapGet("/users/me", async (IQueryHandler<GetCurrentUser.Query, GetCurrentUser.Response> handler, CancellationToken ct) =>
                (await handler.HandleAsync(new GetCurrentUser.Query(), ct)).ToHttpResult())
            .WithTags("Users")
            .WithName(RouteNames.GetCurrentUser)
            .WithSummary("Поточний користувач")
            .Produces<GetCurrentUser.Response>();
    }
}
