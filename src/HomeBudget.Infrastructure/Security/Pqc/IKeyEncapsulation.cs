namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Key encapsulation mechanism (KEM): establishes a shared secret using the master public key.</summary>
public interface IKeyEncapsulation
{
    string Algorithm { get; }

    /// <summary>SHA-256 fingerprint of the master public key, to know which key wrapped a secret.</summary>
    byte[] PublicKeyFingerprint { get; }

    EncapsulatedSecret Encapsulate();

    byte[] Decapsulate(ReadOnlySpan<byte> encapsulation);
}

public sealed record EncapsulatedSecret(byte[] Encapsulation, byte[] Secret);
