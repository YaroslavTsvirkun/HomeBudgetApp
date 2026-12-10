namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Names of the post-quantum algorithms (FIPS 203/204/205) used by the application.</summary>
public static class PqcAlgorithms
{
    /// <summary>FIPS 203 key encapsulation, security category 3.</summary>
    public const string MlKem768 = "ML-KEM-768";

    /// <summary>FIPS 204 lattice signature, security category 3. Fast; used for high-volume audit records.</summary>
    public const string MlDsa65 = "ML-DSA-65";

    /// <summary>FIPS 205 stateless hash-based signature. Conservative assumptions; used for long-lived key material.</summary>
    public const string SlhDsaSha2128s = "SLH-DSA-SHA2-128s";
}
