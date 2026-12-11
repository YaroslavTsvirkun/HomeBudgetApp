using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;

namespace HomeBudget.Application.Behaviors;

/// <summary>Rejects malformed requests before any data is loaded.</summary>
internal sealed class ValidationCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var errors = ValidationRunner.Run(validators, command);
        return errors.Count == 0
            ? inner.HandleAsync(command, cancellationToken)
            : Task.FromResult(Result.Fail<TResponse>(Failure.Invalid(errors)));
    }
}

internal sealed class ValidationQueryDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        var errors = ValidationRunner.Run(validators, query);
        return errors.Count == 0
            ? inner.HandleAsync(query, cancellationToken)
            : Task.FromResult(Result.Fail<TResponse>(Failure.Invalid(errors)));
    }
}

internal static class ValidationRunner
{
    public static IReadOnlyList<Failure> Run<T>(IEnumerable<IValidator<T>> validators, T request) =>
        [.. validators.SelectMany(v => v.Validate(request))];
}
