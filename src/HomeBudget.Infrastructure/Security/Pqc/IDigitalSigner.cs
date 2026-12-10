namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Post-quantum digital signature.</summary>
public interface IDigitalSigner
{
    string Algorithm { get; }

    byte[] Sign(ReadOnlySpan<byte> data);

    bool Verify(ReadOnlySpan<byte> data, byte[] signature);
}

/// <summary>Signs audit records (high volume) — ML-DSA.</summary>
public interface IAuditSigner : IDigitalSigner;

/// <summary>Signs long-lived key material (low volume, conservative) — SLH-DSA.</summary>
public interface IKeyAttestationSigner : IDigitalSigner;
