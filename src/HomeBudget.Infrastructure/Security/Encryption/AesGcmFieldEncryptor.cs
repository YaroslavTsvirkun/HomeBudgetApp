using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using HomeBudget.Infrastructure.Security.KeyManagement;

namespace HomeBudget.Infrastructure.Security.Encryption;

/// <summary>
/// AES-256-GCM with data keys from the ML-KEM-protected key ring.
/// Layout: <c>version(1) | keyId(16) | nonce(12) | tag(16) | ciphertext</c>; the header is authenticated as AAD.
/// </summary>
internal sealed class AesGcmFieldEncryptor(IDataKeyRing keyRing) : IFieldEncryptor
{
    private const byte FormatVersion = 1;
    private const int KeyIdSize = 16;
    private const int HeaderSize = 1 + KeyIdSize;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int Overhead = HeaderSize + NonceSize + TagSize;

    public byte[] Encrypt(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var key = keyRing.Active;
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var output = new byte[Overhead + plainBytes.Length];
        var span = output.AsSpan();

        span[0] = FormatVersion;
        key.Id.TryWriteBytes(span.Slice(1, KeyIdSize));
        var header = span[..HeaderSize];
        var nonce = span.Slice(HeaderSize, NonceSize);
        var tag = span.Slice(HeaderSize + NonceSize, TagSize);
        var cipher = span[Overhead..];

        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(key.Key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipher, tag, header);
        CryptographicOperations.ZeroMemory(plainBytes);
        return output;
    }

    public string Decrypt(byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        if (ciphertext.Length < Overhead || ciphertext[0] != FormatVersion)
        {
            throw new CryptographicException("Unsupported encrypted field format.");
        }

        var span = ciphertext.AsSpan();
        var header = span[..HeaderSize];
        var key = keyRing.Find(new Guid(span.Slice(1, KeyIdSize)));
        var nonce = span.Slice(HeaderSize, NonceSize);
        var tag = span.Slice(HeaderSize + NonceSize, TagSize);
        var cipher = span[Overhead..];

        var plain = cipher.Length <= 1024 ? stackalloc byte[cipher.Length] : new byte[cipher.Length];
        using var aes = new AesGcm(key.Key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain, header);
        var result = Encoding.UTF8.GetString(plain);
        CryptographicOperations.ZeroMemory(plain);
        return result;
    }
}
