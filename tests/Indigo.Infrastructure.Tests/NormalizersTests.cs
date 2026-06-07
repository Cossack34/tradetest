using Indigo.Domain.Entities;
using Indigo.Domain.Enums;
using Indigo.Infrastructure.Normalization;

namespace Indigo.Infrastructure.Tests;

public sealed class NormalizersTests
{
    private static readonly DateTimeOffset ReceivedAtUtc =
        new(2026, 6, 7, 18, 0, 1, TimeSpan.Zero);

    [Fact]
    public void AlphaTickNormalizer_ParsesAlphaPayload()
    {
        var normalizer = new AlphaTickNormalizer();
        var message = new RawExchangeMessage(
            "Alpha",
            ExchangeMessageFormat.Alpha,
            """{"symbol":"btcusdt","price":68000.12,"qty":0.41,"ts":"2026-06-07T18:00:00.123Z"}""",
            ReceivedAtUtc);

        var result = normalizer.TryNormalize(message, out var tick);

        Assert.True(result);
        Assert.NotNull(tick);
        Assert.Equal("Alpha", tick.Source);
        Assert.Equal("BTCUSDT", tick.Ticker);
        Assert.Equal(68000.12m, tick.Price);
        Assert.Equal(0.41m, tick.Volume);
        Assert.Equal(ReceivedAtUtc, tick.ReceivedAtUtc);
        Assert.Equal(message.Payload, tick.RawPayload);
    }

    [Fact]
    public void BetaTickNormalizer_ParsesStringNumbersAndUnixMilliseconds()
    {
        var normalizer = new BetaTickNormalizer();
        var timestamp = new DateTimeOffset(2026, 6, 7, 18, 0, 0, TimeSpan.Zero);
        var message = new RawExchangeMessage(
            "Beta",
            ExchangeMessageFormat.Beta,
            $$"""{"ticker":"BTC-USDT","last":"68000.12","volume":"0.41","timestamp":{{timestamp.ToUnixTimeMilliseconds()}}}""",
            ReceivedAtUtc);

        var result = normalizer.TryNormalize(message, out var tick);

        Assert.True(result);
        Assert.NotNull(tick);
        Assert.Equal("BTCUSDT", tick.Ticker);
        Assert.Equal(68000.12m, tick.Price);
        Assert.Equal(0.41m, tick.Volume);
        Assert.Equal(timestamp, tick.TimestampUtc);
    }

    [Fact]
    public void GammaTickNormalizer_ParsesCompactPayloadAndUnixMicroseconds()
    {
        var normalizer = new GammaTickNormalizer();
        var timestamp = new DateTimeOffset(2026, 6, 7, 18, 0, 0, TimeSpan.Zero);
        var microseconds = timestamp.ToUnixTimeMilliseconds() * 1000;
        var message = new RawExchangeMessage(
            "Gamma",
            ExchangeMessageFormat.Gamma,
            $$"""{"s":"ETHUSDT","p":3500.5,"v":1.25,"time":{{microseconds}}}""",
            ReceivedAtUtc);

        var result = normalizer.TryNormalize(message, out var tick);

        Assert.True(result);
        Assert.NotNull(tick);
        Assert.Equal("ETHUSDT", tick.Ticker);
        Assert.Equal(3500.5m, tick.Price);
        Assert.Equal(1.25m, tick.Volume);
        Assert.Equal(timestamp, tick.TimestampUtc);
    }

    [Fact]
    public void AlphaTickNormalizer_ReturnsFalseForInvalidPayload()
    {
        var normalizer = new AlphaTickNormalizer();
        var message = new RawExchangeMessage(
            "Alpha",
            ExchangeMessageFormat.Alpha,
            """{"symbol":"BTCUSDT","price":-1,"qty":0.41,"ts":"2026-06-07T18:00:00.123Z"}""",
            ReceivedAtUtc);

        var result = normalizer.TryNormalize(message, out var tick);

        Assert.False(result);
        Assert.Null(tick);
    }
}
