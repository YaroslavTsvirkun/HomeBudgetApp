using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Behaviors;

/// <summary>
/// Commits the changes made by a successful command in one database transaction (together with the
/// audit records written by the persistence layer). Handlers only change aggregates and never save.
/// </summary>
internal sealed class UnitOfWorkCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IUnitOfWork unitOfWork) : ICommandHandler<TCommand, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var result = await inner.HandleAsync(command, cancellationToken);
        if (result.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
