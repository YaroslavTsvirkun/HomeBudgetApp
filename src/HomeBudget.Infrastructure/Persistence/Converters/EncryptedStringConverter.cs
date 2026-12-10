using HomeBudget.Infrastructure.Security.Encryption;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HomeBudget.Infrastructure.Persistence.Converters;

/// <summary>Transparently encrypts string columns into <c>bytea</c>.</summary>
internal sealed class EncryptedStringConverter(IFieldEncryptor encryptor)
    : ValueConverter<string, byte[]>(v => encryptor.Encrypt(v), v => encryptor.Decrypt(v));
