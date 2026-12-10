namespace HomeBudget.Infrastructure.Security.KeyManagement;

/// <summary>In-memory set of unwrapped data encryption keys.</summary>
public interface IDataKeyRing
{
    bool IsLoaded { get; }

    DataKey Active { get; }

    DataKey Find(Guid keyId);
}

/// <summary>Unwrapped 256-bit symmetric key.</summary>
public sealed record DataKey(Guid Id, byte[] Key);
