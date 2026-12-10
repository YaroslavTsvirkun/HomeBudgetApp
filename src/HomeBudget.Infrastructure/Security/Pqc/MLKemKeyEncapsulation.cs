using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Kems;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>ML-KEM-768 (FIPS 203) via BouncyCastle.</summary>
internal sealed class MLKemKeyEncapsulation : IKeyEncapsulation
{
    private readonly MLKemPrivateKeyParameters _privateKey;
    private readonly MLKemPublicKeyParameters _publicKey;

    public MLKemKeyEncapsulation(PqcKeySet keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        _privateKey = keys.KeyEncapsulationKey;
        _publicKey = _privateKey.GetPublicKey();
        PublicKeyFingerprint = SHA256.HashData(_publicKey.GetEncoded());
    }

    public string Algorithm => PqcAlgorithms.MlKem768;

    public byte[] PublicKeyFingerprint { get; }

    public EncapsulatedSecret Encapsulate()
    {
        var encapsulator = new MLKemEncapsulator(_publicKey.Parameters);
        encapsulator.Init(new ParametersWithRandom(_publicKey, new SecureRandom()));
        var encapsulation = new byte[encapsulator.EncapsulationLength];
        var secret = new byte[encapsulator.SecretLength];
        encapsulator.Encapsulate(encapsulation, secret);
        return new EncapsulatedSecret(encapsulation, secret);
    }

    public byte[] Decapsulate(ReadOnlySpan<byte> encapsulation)
    {
        var decapsulator = new MLKemDecapsulator(_privateKey.Parameters);
        decapsulator.Init(_privateKey);
        var secret = new byte[decapsulator.SecretLength];
        decapsulator.Decapsulate(encapsulation, secret);
        return secret;
    }
}
