using System.Diagnostics;
using HomeBudget.Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace HomeBudget.Application.Behaviors;

/// <summary>Outermost pipeline step: logs every use case with its outcome and duration.</summary>
internal sealed class LoggingCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    ILogger<LoggingCommandDecorator<TCommand, TResponse>> logger) : ICommandHandler<TCommand, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var result = await inner.HandleAsync(command, cancellationToken);
        UseCaseLog.Completed(logger, typeof(TCommand), result.Failure, Stopwatch.GetElapsedTime(started));
        return result;
    }
}

internal sealed class LoggingQueryDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    ILogger<LoggingQueryDecorator<TQuery, TResponse>> logger) : IQueryHandler<TQuery, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var result = await inner.HandleAsync(query, cancellationToken);
        UseCaseLog.Completed(logger, typeof(TQuery), result.Failure, Stopwatch.GetElapsedTime(started));
        return result;
    }
}

internal static partial class UseCaseLog
{
    public static void Completed(ILogger logger, Type request, Failure? failure, TimeSpan elapsed)
    {
        var name = request.DeclaringType is { } slice ? $"{slice.Name}.{request.Name}" : request.Name;
        if (failure is null)
        {
            Succeeded(logger, name, elapsed.TotalMilliseconds);
        }
        else
        {
            Failed(logger, name, failure.Code, failure.Kind, elapsed.TotalMilliseconds);
        }
    }

    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "Use case {UseCase} succeeded in {ElapsedMs:0.0} ms")]
    private static partial void Succeeded(ILogger logger, string useCase, double elapsedMs);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message = "Use case {UseCase} failed with {FailureCode} ({FailureKind}) in {ElapsedMs:0.0} ms")]
    private static partial void Failed(ILogger logger, string useCase, string failureCode, FailureKind failureKind, double elapsedMs);
}
