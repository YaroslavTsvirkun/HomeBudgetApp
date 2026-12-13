using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Features.Users;
using HomeBudget.Domain.Users;

namespace HomeBudget.Application.Tests;

public sealed class UserSignInTests
{
    private readonly FakeUserRepository _users = new();

    [Fact]
    public async Task FirstSignInCreatesALocalUser()
    {
        var result = await SignIn(new SignInExternalUser.Command("kc-1", "Olena@Example.com", true, "Олена Демо"));

        var user = Assert.Single(_users.Items);
        Assert.Equal(user.Id.Value, result.Value);
        Assert.Equal("kc-1", user.ExternalSubject);
        Assert.Equal("olena@example.com", user.Email.Value);
        Assert.Equal("Олена Демо", user.DisplayName);
    }

    [Fact]
    public async Task RepeatedSignInFindsTheSameUser()
    {
        var first = await SignIn(new SignInExternalUser.Command("kc-1", "olena@example.com", true, "Олена"));

        var second = await SignIn(new SignInExternalUser.Command("kc-1", "changed@example.com", true, "Інше ім'я"));

        Assert.Equal(first.Value, second.Value);
        Assert.Single(_users.Items);
    }

    [Fact]
    public async Task NameFallsBackToTheEmailLocalPart()
    {
        await SignIn(new SignInExternalUser.Command("kc-1", "olena@example.com", true, "  "));

        Assert.Equal("olena", Assert.Single(_users.Items).DisplayName);
    }

    [Fact]
    public async Task VerifiedEmailLinksAUserRegisteredBeforeTheProvider()
    {
        var existing = User.Register("Олена", EmailAddress.Create("olena@example.com"));
        _users.Add(existing);

        var result = await SignIn(new SignInExternalUser.Command("kc-1", "olena@example.com", true, null));

        Assert.Equal(existing.Id.Value, result.Value);
        Assert.Equal("kc-1", existing.ExternalSubject);
    }

    [Fact]
    public async Task UnverifiedEmailDoesNotTakeOverAnExistingUser()
    {
        var existing = User.Register("Олена", EmailAddress.Create("olena@example.com"));
        _users.Add(existing);

        var result = await SignIn(new SignInExternalUser.Command("kc-attacker", "olena@example.com", false, null));

        Assert.Equal("user.email.taken", result.Failure!.Code);
        Assert.Null(existing.ExternalSubject);
    }

    [Fact]
    public async Task EmailOfAnotherLinkedAccountIsAConflict()
    {
        _users.Add(User.Register("Олена", EmailAddress.Create("olena@example.com"), "kc-1"));

        var result = await SignIn(new SignInExternalUser.Command("kc-2", "olena@example.com", true, null));

        Assert.Equal(FailureKind.Conflict, result.Failure!.Kind);
    }

    [Fact]
    public void TokenWithoutEmailIsRejected()
    {
        var failures = new SignInExternalUser.Validator().Validate(new SignInExternalUser.Command("kc-1", null, false, null));

        Assert.Equal("user.email.invalid", Assert.Single(failures).Code);
    }

    private Task<Result<Guid>> SignIn(SignInExternalUser.Command command) =>
        new SignInExternalUser.Handler(_users).HandleAsync(command, TestContext.Current.CancellationToken);
}
