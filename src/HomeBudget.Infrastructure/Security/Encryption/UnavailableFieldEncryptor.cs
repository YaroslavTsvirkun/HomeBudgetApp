namespace HomeBudget.Infrastructure.Security.Encryption;

/// <summary>
/// Used where only the model shape is needed (design-time tooling, migration runner).
/// Any attempt to read or write encrypted data fails loudly.
/// </summary>
internal sealed class UnavailableFieldEncryptor : IFieldEncryptor
{
    public byte[] Encrypt(string plaintext) => throw Unavailable();

    public string Decrypt(byte[] ciphertext) => throw Unavailable();

    private static InvalidOperationException Unavailable() =>
        new("Field encryption is not available in this host (design-time / migrations only).");
}
