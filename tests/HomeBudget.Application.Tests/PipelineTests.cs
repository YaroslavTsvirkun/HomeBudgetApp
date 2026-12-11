using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Behaviors;
using HomeBudget.Application.Features.Budgets;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HomeBudget.Application.Tests;

public sealed class PipelineTests
{
    private sealed record Ping(int Value);

    private sealed class PingValidator : Validator<Ping>
    {
        protected override void Define(Ping instance, RuleSet rules) => rules
            .Must(instance.Value > 0, "ping.positive", "Value must be positive.")
            .Must(instance.Value < 100, "ping.small", "Value must be below 100.")
            .Must(instance.Value % 2 == 0, "ping.even", "Value must be even.");
    }

    private sealed class PingHandler : ICommandHandler<Ping, int>
    {
        public int Calls { get; private set; }

        public Task<Result<int>> HandleAsync(Ping command, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult<Result<int>>(command.Value == 42 ? Failure.Conflict("ping.taken", "Taken.") : command.Value);
        }
    }

    [Fact]
    public async Task InvalidRequestNeverReachesTheHandler()
    {
        var handler = new PingHandler();
        var pipeline = new ValidationCommandDecorator<Ping, int>(handler, [new PingValidator()]);

        var result = await pipeline.HandleAsync(new Ping(-1), TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(0, handler.Calls);
        Assert.Equal(FailureKind.Validation, result.Failure!.Kind);
        Assert.Equal("validation.failed", result.Failure.Code);
        Assert.Equal(["ping.positive", "ping.even"], result.Failure.Details.Select(d => d.Code));
    }

    [Fact]
    public async Task SingleValidationFailureIsReportedDirectly()
    {
        var pipeline = new ValidationCommandDecorator<Ping, int>(new PingHandler(), [new PingValidator()]);

        var result = await pipeline.HandleAsync(new Ping(102), TestContext.Current.CancellationToken);

        Assert.Equal("ping.small", result.Failure!.Code);
        Assert.Empty(result.Failure.Details);
    }

    [Fact]
    public async Task UnitOfWorkCommitsOnlySuccessfulCommands()
    {
        var unitOfWork = new FakeUnitOfWork();
        var pipeline = new UnitOfWorkCommandDecorator<Ping, int>(new PingHandler(), unitOfWork);

        var success = await pipeline.HandleAsync(new Ping(2), TestContext.Current.CancellationToken);
        var failure = await pipeline.HandleAsync(new Ping(42), TestContext.Current.CancellationToken);

        Assert.True(success.IsSuccess);
        Assert.False(failure.IsSuccess);
        Assert.Equal(1, unitOfWork.SaveCount);
    }

    [Fact]
    public void HandlersAreResolvedThroughTheWholePipeline()
    {
        var services = new ServiceCollection();
        services.AddHomeBudgetApplication();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();
        services.AddSingleton<IHouseholdRepository, FakeHouseholdRepository>();
        services.AddSingleton<ICategoryRepository, FakeCategoryRepository>();
        services.AddSingleton<IBudgetRepository, FakeBudgetRepository>();
        services.AddSingleton<Abstractions.Identity.ICurrentUser>(new FakeCurrentUser(null));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateBudget.Command, Guid>>();

        Assert.IsType<LoggingCommandDecorator<CreateBudget.Command, Guid>>(handler);
    }
}
