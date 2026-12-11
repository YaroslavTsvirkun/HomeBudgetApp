namespace HomeBudget.Application.Abstractions.Security;

/// <summary>Verifies post-quantum signatures of audit records (implemented with ML-DSA in Infrastructure).</summary>
public interface IAuditSignatureVerifier
{
    string Algorithm { get; }

    bool Verify(ReadOnlySpan<byte> payload, byte[] signature);
}
