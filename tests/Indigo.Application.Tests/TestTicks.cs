using Indigo.Domain.Entities;
using Indigo.Domain.Enums;

namespace Indigo.Application.Tests;

internal static class TestTicks
{
    private static readonly DateTimeOffset DefaultTimestamp =
        new(2026, 6, 7, 18, 0, 0, TimeSpan.Zero);

    public static NormalizedTick Create(
        string source = "Alpha",
        string ticker = "BTCUSDT",
        decimal price = 68000.12m,
        decimal volume = 0.42m,
        DateTimeOffset? timestampUtc = null,
        DateTimeOffset? receivedAtUtc = null,
        string rawPayload = """{"symbol":"BTCUSDT"}""")
    {
        return new NormalizedTick(
            source,
            ticker,
            price,
            volume,
            timestampUtc ?? DefaultTimestamp,
            receivedAtUtc ?? DefaultTimestamp.AddMilliseconds(10),
            rawPayload);
    }

    public static RawExchangeMessage CreateRawMessage(
        string source = "Alpha",
        ExchangeMessageFormat format = ExchangeMessageFormat.Alpha,
        string payload = """{"symbol":"BTCUSDT"}""",
        DateTimeOffset? receivedAtUtc = null)
    {
        return new RawExchangeMessage(
            source,
            format,
            payload,
            receivedAtUtc ?? DefaultTimestamp.AddMilliseconds(10));
    }
}
