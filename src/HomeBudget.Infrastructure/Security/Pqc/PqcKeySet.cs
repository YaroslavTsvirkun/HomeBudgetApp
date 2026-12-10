using Org.BouncyCastle.Crypto.Parameters;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Server-side post-quantum key material (master keys).</summary>
public sealed record PqcKeySet(
    MLKemPrivateKeyParameters KeyEncapsulationKey,
    MLDsaPrivateKeyParameters AuditSigningKey,
    SlhDsaPrivateKeyParameters KeyAttestationKey);
