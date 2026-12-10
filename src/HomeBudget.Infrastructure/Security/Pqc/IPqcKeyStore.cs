namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>Source of the master post-quantum keys (file system, configuration, KMS, …).</summary>
public interface IPqcKeyStore
{
    PqcKeySet Load();
}
