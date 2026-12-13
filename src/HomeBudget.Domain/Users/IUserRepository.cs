using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Users;

public interface IUserRepository
{
    Task<User?> FindAsync(UserId id, CancellationToken cancellationToken = default);

    Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task<User?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    void Add(User user);
}
