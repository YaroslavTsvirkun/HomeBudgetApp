using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Recurring;

public enum RecurrenceFrequency
{
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
    Yearly = 4,
}

/// <summary>
/// "Every <see cref="Interval"/> <see cref="Frequency"/> starting on <see cref="StartsOn"/>, optionally until <see cref="EndsOn"/>".
/// Occurrences are always computed from the start date, so a schedule anchored on the 31st yields
/// 31 Jan, 28/29 Feb, 31 Mar (no drift to the shortest month).
/// </summary>
public sealed record RecurrenceSchedule
{
    public const int MaxInterval = 99;

    private RecurrenceSchedule(RecurrenceFrequency frequency, int interval, DateOnly startsOn, DateOnly? endsOn)
    {
        Frequency = frequency;
        Interval = interval;
        StartsOn = startsOn;
        EndsOn = endsOn;
    }

    public RecurrenceFrequency Frequency { get; private init; }

    public int Interval { get; private init; }

    public DateOnly StartsOn { get; private init; }

    public DateOnly? EndsOn { get; private init; }

    public static RecurrenceSchedule Create(RecurrenceFrequency frequency, int interval, DateOnly startsOn, DateOnly? endsOn = null)
    {
        if (!Enum.IsDefined(frequency))
        {
            throw new DomainException("recurrence.frequency.invalid", "Unknown recurrence frequency.");
        }

        if (interval is < 1 or > MaxInterval)
        {
            throw new DomainException("recurrence.interval.invalid", $"Interval must be between 1 and {MaxInterval}.");
        }

        if (endsOn < startsOn)
        {
            throw new DomainException("recurrence.end.invalid", "End date must not be before the start date.");
        }

        return new RecurrenceSchedule(frequency, interval, startsOn, endsOn);
    }

    /// <summary>Date of the occurrence with the given zero-based index.</summary>
    public DateOnly OccurrenceAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        var steps = checked(index * Interval);
        return Frequency switch
        {
            RecurrenceFrequency.Daily => StartsOn.AddDays(steps),
            RecurrenceFrequency.Weekly => StartsOn.AddDays(checked(steps * 7)),
            RecurrenceFrequency.Monthly => StartsOn.AddMonths(steps),
            RecurrenceFrequency.Yearly => StartsOn.AddYears(steps),
            _ => throw new InvalidOperationException($"Unsupported frequency {Frequency}."),
        };
    }

    public bool Covers(DateOnly date) => date >= StartsOn && (EndsOn is null || date <= EndsOn);

    /// <summary>
    /// How many occurrences fall on an average month (Gregorian year = 365.2425 days), used to compare
    /// the monthly burden of weekly, monthly and yearly payments.
    /// </summary>
    public decimal OccurrencesPerMonth => Frequency switch
    {
        RecurrenceFrequency.Daily => DaysPerMonth / Interval,
        RecurrenceFrequency.Weekly => DaysPerMonth / (7m * Interval),
        RecurrenceFrequency.Monthly => 1m / Interval,
        RecurrenceFrequency.Yearly => 1m / (12m * Interval),
        _ => throw new InvalidOperationException($"Unsupported frequency {Frequency}."),
    };

    private const decimal DaysPerMonth = 365.2425m / 12m;

}
