using HomeBudget.Domain.Users;
using HomeBudget.Infrastructure.Persistence.Configurations;
using HomeBudget.Infrastructure.Security.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HomeBudget.Infrastructure.Persistence.Interceptors;

/// <summary>Maintains HMAC blind indexes for encrypted columns that must be searchable.</summary>
internal sealed class BlindIndexInterceptor(IBlindIndexer indexer) : SaveChangesInterceptor
{
    public const string UserEmailPurpose = "user.email";

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<User>())
        {
            if (entry.State is EntityState.Added || (entry.State is EntityState.Modified && entry.Property(u => u.Email).IsModified))
            {
                entry.Property<byte[]>(UserConfiguration.EmailIndex).CurrentValue =
                    indexer.Compute(UserEmailPurpose, entry.Entity.Email.Value);
            }
        }
    }
}
