using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>ML-DSA-65 (FIPS 204) via BouncyCastle (hedged/randomized signing).</summary>
internal sealed class MLDsaDigitalSigner(PqcKeySet keys) : IAuditSigner
{
    private readonly MLDsaPrivateKeyParameters _privateKey = keys.AuditSigningKey;
    private readonly MLDsaPublicKeyParameters _publicKey = keys.AuditSigningKey.GetPublicKey();

    public string Algorithm => PqcAlgorithms.MlDsa65;

    public byte[] Sign(ReadOnlySpan<byte> data)
    {
        var signer = new MLDsaSigner(_privateKey.Parameters, deterministic: false);
        signer.Init(true, new ParametersWithRandom(_privateKey, new SecureRandom()));
        signer.BlockUpdate(data);
        return signer.GenerateSignature();
    }

    public bool Verify(ReadOnlySpan<byte> data, byte[] signature)
    {
        var verifier = new MLDsaSigner(_publicKey.Parameters, deterministic: false);
        verifier.Init(false, _publicKey);
        verifier.BlockUpdate(data);
        return verifier.VerifySignature(signature);
    }
}
