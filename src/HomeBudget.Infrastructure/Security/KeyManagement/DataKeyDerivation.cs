using System.Security.Cryptography;
using System.Text;

namespace HomeBudget.Infrastructure.Security.KeyManagement;

/// <summary>HKDF-SHA256 derivations from KEM secrets / master seeds.</summary>
internal static class DataKeyDerivation
{
    public const int KeySize = 32;

    private static readonly byte[] DekInfo = Encoding.ASCII.GetBytes("homebudget/dek/aes-256-gcm/v1");
    private static readonly byte[] BlindIndexInfo = Encoding.ASCII.GetBytes("homebudget/blind-index/hmac-sha256/v1");

    public static byte[] DeriveDataKey(byte[] kemSecret, Guid keyId) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, kemSecret, KeySize, keyId.ToByteArray(), DekInfo);

    public static byte[] DeriveBlindIndexKey(byte[] masterSeed) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, masterSeed, KeySize, salt: [], BlindIndexInfo);
}
