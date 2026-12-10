namespace HomeBudget.Infrastructure.Security.Pqc;

public sealed class PqcOptions
{
    public const string SectionName = "Security:Pqc";

    /// <summary>Where master keys come from.</summary>
    public PqcKeySource KeySource { get; set; } = PqcKeySource.Configuration;

    /// <summary>Directory for <see cref="PqcKeySource.FileSystem"/> (development only).</summary>
    public string KeyDirectory { get; set; } = ".keys";

    /// <summary>Base64 seeds/encodings for <see cref="PqcKeySource.Configuration"/> (use a secret store!).</summary>
    public string? MlKemSeed { get; set; }

    public string? MlDsaSeed { get; set; }

    public string? SlhDsaPrivateKey { get; set; }
}

public enum PqcKeySource
{
    /// <summary>Keys provided via configuration (user secrets, Key Vault, environment).</summary>
    Configuration = 0,

    /// <summary>Keys generated on first run and stored as a local JSON file. Development only.</summary>
    FileSystem = 1,
}
