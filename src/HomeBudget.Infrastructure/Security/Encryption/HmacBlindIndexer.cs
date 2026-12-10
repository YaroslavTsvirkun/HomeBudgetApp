using System.Security.Cryptography;
using System.Text;
using HomeBudget.Infrastructure.Security.KeyManagement;
using HomeBudget.Infrastructure.Security.Pqc;

namespace HomeBudget.Infrastructure.Security.Encryption;

internal sealed class HmacBlindIndexer(PqcKeySet keys) : IBlindIndexer
{
    private readonly byte[] _key = DataKeyDerivation.DeriveBlindIndexKey(keys.KeyEncapsulationKey.GetSeed());

    public byte[] Compute(string purpose, string normalizedValue)
    {
        ArgumentException.ThrowIfNullOrEmpty(purpose);
        ArgumentNullException.ThrowIfNull(normalizedValue);
        return HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{purpose}\u001F{normalizedValue}"));
    }
}
