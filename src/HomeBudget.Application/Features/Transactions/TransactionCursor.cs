using System.Buffers.Text;
using System.Globalization;
using System.Text;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>
/// Позиція в списку транзакцій, упорядкованому за датою операції, часом створення та ідентифікатором (усе за спаданням).
/// Наступна сторінка починається строго після цієї позиції, тож нові операції не зсувають уже завантажені сторінки.
/// Клієнт отримує курсор як непрозорий рядок і лише повертає його назад.
/// </summary>
public sealed record TransactionCursor(DateOnly OccurredOn, DateTimeOffset CreatedAtUtc, TransactionId Id)
{
    private const char Separator = '|';

    public string Encode()
    {
        var raw = string.Join(
            Separator,
            OccurredOn.ToString("O", CultureInfo.InvariantCulture),
            CreatedAtUtc.UtcTicks.ToString(CultureInfo.InvariantCulture),
            Id.Value.ToString("N"));
        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(raw));
    }

    public static TransactionCursor? Decode(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        string raw;
        try
        {
            raw = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(value));
        }
        catch (FormatException)
        {
            return null;
        }

        var parts = raw.Split(Separator);
        if (parts.Length != 3
            || !DateOnly.TryParseExact(parts[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var occurredOn)
            || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            || ticks > DateTimeOffset.MaxValue.UtcTicks
            || !Guid.TryParseExact(parts[2], "N", out var id))
        {
            return null;
        }

        return new TransactionCursor(occurredOn, new DateTimeOffset(ticks, TimeSpan.Zero), TransactionId.From(id));
    }
}
