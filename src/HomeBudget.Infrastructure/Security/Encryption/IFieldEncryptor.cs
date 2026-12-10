namespace HomeBudget.Infrastructure.Security.Encryption;

/// <summary>Encrypts individual column values (authenticated encryption).</summary>
public interface IFieldEncryptor
{
    byte[] Encrypt(string plaintext);

    string Decrypt(byte[] ciphertext);
}
