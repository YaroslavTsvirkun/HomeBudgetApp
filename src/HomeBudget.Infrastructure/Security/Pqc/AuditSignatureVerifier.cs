using HomeBudget.Application.Abstractions.Security;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Adapter exposing only the verification half of the ML-DSA audit signer to the business layer.</summary>
internal sealed class AuditSignatureVerifier(IAuditSigner signer) : IAuditSignatureVerifier
{
    public string Algorithm => signer.Algorithm;

    public bool Verify(ReadOnlySpan<byte> payload, byte[] signature) => signer.Verify(payload, signature);
}
