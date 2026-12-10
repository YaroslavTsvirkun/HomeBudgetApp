namespace HomeBudget.Infrastructure.Security.Encryption;

/// <summary>
/// Keyed deterministic hash (HMAC-SHA256) that allows equality lookups / uniqueness on encrypted columns
/// without revealing the plaintext.
/// </summary>
public interface IBlindIndexer
{
    byte[] Compute(string purpose, string normalizedValue);
}
