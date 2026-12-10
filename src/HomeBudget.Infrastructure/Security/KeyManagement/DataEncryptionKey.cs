using System.Globalization;
using System.Text;

namespace HomeBudget.Infrastructure.Security.KeyManagement;

/// <summary>
/// Envelope-encryption data key (DEK). Only the ML-KEM encapsulation is stored; the symmetric key is
/// re-derived in memory after decapsulation with the master private key. Each record is attested
/// with SLH-DSA so tampering with the key table is detected.
/// </summary>
public sealed class DataEncryptionKey
{
    private DataEncryptionKey(
        Guid id,
        string kemAlgorithm,
        byte[] encapsulation,
        byte[] masterKeyFingerprint,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        KemAlgorithm = kemAlgorithm;
        Encapsulation = encapsulation;
        MasterKeyFingerprint = masterKeyFingerprint;
        CreatedAtUtc = createdAtUtc;
        IsActive = true;
        Attestation = [];
        AttestationAlgorithm = string.Empty;
    }

    public Guid Id { get; private init; }

    public string KemAlgorithm { get; private init; }

    /// <summary>ML-KEM ciphertext; decapsulates to the secret the DEK is derived from.</summary>
    public byte[] Encapsulation { get; private init; }

    /// <summary>SHA-256 of the master ML-KEM public key that produced <see cref="Encapsulation"/>.</summary>
    public byte[] MasterKeyFingerprint { get; private init; }

    public byte[] Attestation { get; private set; }

    public string AttestationAlgorithm { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private init; }

    public bool IsActive { get; private set; }

    public DateTimeOffset? RetiredAtUtc { get; private set; }

    public static DataEncryptionKey Create(string kemAlgorithm, byte[] encapsulation, byte[] masterKeyFingerprint, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), kemAlgorithm, encapsulation, masterKeyFingerprint, now);

    public void Attest(byte[] signature, string algorithm)
    {
        Attestation = signature;
        AttestationAlgorithm = algorithm;
    }

    public void Retire(DateTimeOffset now)
    {
        IsActive = false;
        RetiredAtUtc = now;
    }

    public byte[] GetAttestationPayload()
    {
        var header = Encoding.UTF8.GetBytes(string.Join(
            '\u001F',
            Id.ToString("N"),
            KemAlgorithm,
            (CreatedAtUtc.UtcTicks / TimeSpan.TicksPerMicrosecond).ToString(CultureInfo.InvariantCulture),
            Convert.ToHexString(MasterKeyFingerprint)));
        return [.. header, 0x1F, .. Encapsulation];
    }
}
