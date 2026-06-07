using Indigo.Domain.ValueObjects;

namespace Indigo.Domain.Entities;

public sealed record NormalizedTick(
    string Source,
    string Ticker,
    decimal Price,
    decimal Volume,
    DateTimeOffset TimestampUtc,
    DateTimeOffset ReceivedAtUtc,
    string RawPayload)
{
    public string Source { get; init; } = RequireNonEmpty(Source, nameof(Source));

    public string Ticker { get; init; } = RequireNonEmpty(Ticker, nameof(Ticker)).ToUpperInvariant();

    public decimal Price { get; init; } = RequirePositive(Price, nameof(Price));

    public decimal Volume { get; init; } = RequireNonNegative(Volume, nameof(Volume));

    public DateTimeOffset TimestampUtc { get; init; } = TimestampUtc.ToUniversalTime();

    public DateTimeOffset ReceivedAtUtc { get; init; } = ReceivedAtUtc.ToUniversalTime();

    public string RawPayload { get; init; } = RequireNonEmpty(RawPayload, nameof(RawPayload));

    public DeduplicationKey DeduplicationKey => DeduplicationKey.From(this);

    public string DeduplicationHash => DeduplicationKey.ToStableHash();

    private static string RequireNonEmpty(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be empty.", parameterName);
        }

        return value.Trim();
    }

    private static decimal RequirePositive(decimal value, string parameterName)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Value must be positive.");
        }

        return value;
    }

    private static decimal RequireNonNegative(decimal value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Value cannot be negative.");
        }

        return value;
    }
}
