namespace HomeBudget.Api.Common.Messaging;

/// <summary>Marker for state-changing requests.</summary>
#pragma warning disable CA1040 // Avoid empty interfaces: marker interfaces carry the response type
public interface ICommand<TResponse>;

/// <summary>Marker for side-effect-free requests.</summary>
public interface IQuery<TResponse>;
#pragma warning restore CA1040

public interface ICommandHandler<in TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
