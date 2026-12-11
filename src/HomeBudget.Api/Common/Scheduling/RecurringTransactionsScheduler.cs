using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Recurring;
using Microsoft.Extensions.Options;

namespace HomeBudget.Api.Common.Scheduling;

internal sealed class RecurringTransactionsOptions
{
    public const string SectionName = "RecurringTransactions";

    public bool Enabled { get; set; } = true;

    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);
}

/// <summary>
/// Periodically generates transactions of due recurring templates for every household (runs as the system actor:
/// there is no HTTP user in the background scope).
/// </summary>
internal sealed partial class RecurringTransactionsScheduler(
    IServiceScopeFactory scopeFactory,
    IOptions<RecurringTransactionsOptions> options,
    TimeProvider timeProvider,
    ILogger<RecurringTransactionsScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(options.Value.Interval, timeProvider);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider
                .GetRequiredService<ICommandHandler<ProcessDueRecurringTransactions.Command, ProcessDueRecurringTransactions.Response>>();
            var result = await handler.HandleAsync(new ProcessDueRecurringTransactions.Command(null), cancellationToken);
            if (result.IsSuccess && result.Value.TemplatesProcessed > 0)
            {
                LogProcessed(logger, result.Value.TemplatesProcessed, result.Value.TransactionsCreated, result.Value.TemplatesPaused);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A failed run must not stop the scheduler; the next tick retries (generation is idempotent).
            LogFailed(logger, exception);
        }
    }

    [LoggerMessage(EventId = 2000, Level = LogLevel.Information,
        Message = "Recurring templates processed: {Templates}, transactions created: {Created}, templates paused: {Paused}")]
    private static partial void LogProcessed(ILogger logger, int templates, int created, int paused);

    [LoggerMessage(EventId = 2001, Level = LogLevel.Error, Message = "Processing of recurring transactions failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
