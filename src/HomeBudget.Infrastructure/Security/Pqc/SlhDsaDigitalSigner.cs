using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>SLH-DSA-SHA2-128s (FIPS 205) via BouncyCastle.</summary>
internal sealed class SlhDsaDigitalSigner(PqcKeySet keys) : IKeyAttestationSigner
{
    private readonly SlhDsaPrivateKeyParameters _privateKey = keys.KeyAttestationKey;
    private readonly SlhDsaPublicKeyParameters _publicKey = keys.KeyAttestationKey.GetPublicKey();

    public string Algorithm => PqcAlgorithms.SlhDsaSha2128s;

    public byte[] Sign(ReadOnlySpan<byte> data)
    {
        var signer = new SlhDsaSigner(_privateKey.Parameters, deterministic: false);
        signer.Init(true, new ParametersWithRandom(_privateKey, new SecureRandom()));
        signer.BlockUpdate(data);
        return signer.GenerateSignature();
    }

    public bool Verify(ReadOnlySpan<byte> data, byte[] signature)
    {
        var verifier = new SlhDsaSigner(_publicKey.Parameters, deterministic: false);
        verifier.Init(false, _publicKey);
        verifier.BlockUpdate(data);
        return verifier.VerifySignature(signature);
    }
}
