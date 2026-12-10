using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Generates and (de)serializes PQC keys. Keys are persisted as seeds / private encodings.</summary>
internal static class PqcKeyFactory
{
    public static MLKemParameters KemParameters => MLKemParameters.ml_kem_768;

    public static MLDsaParameters DsaParameters => MLDsaParameters.ml_dsa_65;

    public static SlhDsaParameters SlhParameters => SlhDsaParameters.slh_dsa_sha2_128s;

    public static PqcKeySet Generate()
    {
        var random = new SecureRandom();

        var kemGenerator = new MLKemKeyPairGenerator();
        kemGenerator.Init(new MLKemKeyGenerationParameters(random, KemParameters));

        var dsaGenerator = new MLDsaKeyPairGenerator();
        dsaGenerator.Init(new MLDsaKeyGenerationParameters(random, DsaParameters));

        var slhGenerator = new SlhDsaKeyPairGenerator();
        slhGenerator.Init(new SlhDsaKeyGenerationParameters(random, SlhParameters));

        return new PqcKeySet(
            (MLKemPrivateKeyParameters)kemGenerator.GenerateKeyPair().Private,
            (MLDsaPrivateKeyParameters)dsaGenerator.GenerateKeyPair().Private,
            (SlhDsaPrivateKeyParameters)slhGenerator.GenerateKeyPair().Private);
    }

    public static PqcKeyMaterial Export(PqcKeySet keys) => new(
        Convert.ToBase64String(keys.KeyEncapsulationKey.GetSeed()),
        Convert.ToBase64String(keys.AuditSigningKey.GetSeed()),
        Convert.ToBase64String(keys.KeyAttestationKey.GetEncoded()));

    public static PqcKeySet Import(PqcKeyMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        return new PqcKeySet(
            MLKemPrivateKeyParameters.FromSeed(KemParameters, Decode(material.MlKemSeed, nameof(material.MlKemSeed))),
            MLDsaPrivateKeyParameters.FromSeed(DsaParameters, Decode(material.MlDsaSeed, nameof(material.MlDsaSeed))),
            SlhDsaPrivateKeyParameters.FromEncoding(SlhParameters, Decode(material.SlhDsaPrivateKey, nameof(material.SlhDsaPrivateKey))));
    }

    private static byte[] Decode(string? base64, string name) =>
        string.IsNullOrWhiteSpace(base64)
            ? throw new InvalidOperationException($"PQC key material '{name}' is missing.")
            : Convert.FromBase64String(base64);
}

/// <summary>Serializable form of <see cref="PqcKeySet"/>.</summary>
public sealed record PqcKeyMaterial(string? MlKemSeed, string? MlDsaSeed, string? SlhDsaPrivateKey);
