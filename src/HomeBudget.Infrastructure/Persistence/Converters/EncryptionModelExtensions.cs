using HomeBudget.Infrastructure.Security.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HomeBudget.Infrastructure.Persistence.Converters;

public static class EncryptionModelExtensions
{
    private const string EncryptedAnnotation = "HomeBudget:Encrypted";

    /// <summary>Marks a column for transparent field-level encryption (AES-256-GCM, ML-KEM-wrapped key).</summary>
    public static PropertyBuilder<TProperty> IsEncrypted<TProperty>(this PropertyBuilder<TProperty> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasAnnotation(EncryptedAnnotation, true);
    }

    /// <summary>
    /// Applies encryption converters to all marked properties. A property that already converts to
    /// <see cref="string"/> (e.g. a value object) gets the encryption composed on top of it.
    /// </summary>
    internal static void ApplyFieldEncryption(this ModelBuilder modelBuilder, IFieldEncryptor encryptor)
    {
        var encrypted = new EncryptedStringConverter(encryptor);
        var properties = modelBuilder.Model.GetEntityTypes()
            .SelectMany(e => e.GetDeclaredProperties())
            .Where(p => p.FindAnnotation(EncryptedAnnotation)?.Value is true);

        foreach (var property in properties)
        {
            var existing = property.GetValueConverter();
            ValueConverter converter = existing switch
            {
                null when property.ClrType == typeof(string) => encrypted,
                not null when existing.ProviderClrType == typeof(string) => existing.ComposeWith(encrypted),
                _ => throw new InvalidOperationException(
                    $"Property {property.DeclaringType.DisplayName()}.{property.Name} must be a string or convert to string to be encrypted."),
            };

            property.SetValueConverter(converter);
        }
    }
}
