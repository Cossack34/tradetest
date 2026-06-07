using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Indigo.Domain.Entities;

namespace Indigo.Domain.ValueObjects;

public readonly record struct DeduplicationKey(
    string Source,
    string Ticker,
    decimal Price,
    decimal Volume,
    DateTimeOffset TimestampUtc)
{
    public static DeduplicationKey From(NormalizedTick tick)
    {
        ArgumentNullException.ThrowIfNull(tick);

        return new DeduplicationKey(
            tick.Source,
            tick.Ticker,
            tick.Price,
            tick.Volume,
            tick.TimestampUtc);
    }

    public string ToStableHash()
    {
        var text = FormattableString.Invariant(
            $"{Source}|{Ticker}|{Price:G29}|{Volume:G29}|{TimestampUtc.UtcDateTime:O}");

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))
            .ToLower(CultureInfo.InvariantCulture);
    }
}
