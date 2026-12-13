using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Users;

namespace HomeBudget.Domain.Tests;

public sealed class UserTests
{
    [Fact]
    public void EmailIsTrimmedAndLowerCased()
    {
        Assert.Equal("olena@example.com", EmailAddress.Create("  Olena@Example.COM ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("olena")]
    [InlineData("olena@")]
    [InlineData("Олена <olena@example.com>")]
    public void InvalidEmailIsRejected(string email)
    {
        var error = Assert.Throws<DomainException>(() => EmailAddress.Create(email));

        Assert.Equal("user.email.invalid", error.Code);
    }

    [Fact]
    public void UserRegisteredThroughProviderKeepsItsSubject()
    {
        var user = User.Register("Олена", EmailAddress.Create("olena@example.com"), "kc-subject-1");

        Assert.Equal("kc-subject-1", user.ExternalSubject);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void ExistingUserIsLinkedOnceAndRelinkingToTheSameSubjectIsHarmless()
    {
        var user = User.Register("Олена", EmailAddress.Create("olena@example.com"));

        user.LinkExternalSubject("kc-subject-1");
        user.LinkExternalSubject("kc-subject-1");

        Assert.Equal("kc-subject-1", user.ExternalSubject);
    }

    [Fact]
    public void LinkedUserCannotBeMovedToAnotherAccount()
    {
        var user = User.Register("Олена", EmailAddress.Create("olena@example.com"), "kc-subject-1");

        var error = Assert.Throws<DomainException>(() => user.LinkExternalSubject("kc-subject-2"));

        Assert.Equal("user.identity.conflict", error.Code);
        Assert.Equal("kc-subject-1", user.ExternalSubject);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void DisplayNameIsRequired(string name)
    {
        var error = Assert.Throws<DomainException>(() => User.Register(name, EmailAddress.Create("olena@example.com")));

        Assert.Equal("user.name.invalid", error.Code);
    }
}
