using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Users;

namespace HomeBudget.Api.Features.Users;

public static class RegisterUser
{
    public sealed record Request(string DisplayName, string Email);

    public sealed record Command(string DisplayName, string Email) : ICommand<Guid>;

    internal sealed class Handler(IUserRepository users, IUnitOfWork unitOfWork) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var email = EmailAddress.Create(command.Email);
            if (await users.ExistsWithEmailAsync(email, cancellationToken))
            {
                return Error.Conflict("user.email.taken", "A user with this e-mail already exists.");
            }

            var user = User.Register(command.DisplayName, email);
            users.Add(user);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return user.Id.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/users", async (Request request, ICommandHandler<Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new Command(request.DisplayName, request.Email), ct))
                        .ToHttpResult(id => TypedResults.Created($"/api/users/{id}", new { id })))
                .AllowAnonymous()
                .WithTags("Users")
                .WithName(nameof(RegisterUser));
    }
}
