using System.Collections.Frozen;
using System.Security.Cryptography;

namespace HomeBudget.Infrastructure.Security.KeyManagement;

internal sealed class DataKeyRing : IDataKeyRing
{
    private volatile State? _state;

    public bool IsLoaded => _state is not null;

    public DataKey Active => Current.Active;

    public DataKey Find(Guid keyId) =>
        Current.Keys.TryGetValue(keyId, out var key)
            ? key
            : throw new CryptographicException($"Data encryption key {keyId} is not available.");

    internal void Load(IEnumerable<DataKey> keys, Guid activeKeyId)
    {
        var map = keys.ToFrozenDictionary(k => k.Id);
        _state = new State(map, map[activeKeyId]);
    }

    private State Current => _state ?? throw new InvalidOperationException(
        "Data key ring is not initialized yet. Ensure DataKeyRingInitializer has run.");

    private sealed record State(FrozenDictionary<Guid, DataKey> Keys, DataKey Active);
}
