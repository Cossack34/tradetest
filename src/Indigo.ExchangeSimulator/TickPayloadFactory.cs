using System.Globalization;
using System.Text.Json;
using Indigo.Domain.Enums;

namespace Indigo.ExchangeSimulator;

public sealed class TickPayloadFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string Create(ExchangeMessageFormat format, GeneratedTick tick)
    {
        return format switch
        {
            ExchangeMessageFormat.Alpha => CreateAlpha(tick),
            ExchangeMessageFormat.Beta => CreateBeta(tick),
            ExchangeMessageFormat.Gamma => CreateGamma(tick),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown exchange format.")
        };
    }

    private static string CreateAlpha(GeneratedTick tick)
    {
        return JsonSerializer.Serialize(new
        {
            symbol = tick.Ticker,
            price = tick.Price,
            qty = tick.Volume,
            ts = tick.TimestampUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)
        }, JsonOptions);
    }

    private static string CreateBeta(GeneratedTick tick)
    {
        return JsonSerializer.Serialize(new
        {
            ticker = ToDashedTicker(tick.Ticker),
            last = tick.Price.ToString("G29", CultureInfo.InvariantCulture),
            volume = tick.Volume.ToString("G29", CultureInfo.InvariantCulture),
            timestamp = tick.TimestampUtc.ToUnixTimeMilliseconds()
        }, JsonOptions);
    }

    private static string CreateGamma(GeneratedTick tick)
    {
        return JsonSerializer.Serialize(new
        {
            s = tick.Ticker,
            p = tick.Price,
            v = tick.Volume,
            time = tick.TimestampUtc.ToUnixTimeMilliseconds() * 1000
        }, JsonOptions);
    }

    private static string ToDashedTicker(string ticker)
    {
        return ticker.EndsWith("USDT", StringComparison.OrdinalIgnoreCase)
            ? string.Concat(ticker.AsSpan(0, ticker.Length - 4), "-", ticker.AsSpan(ticker.Length - 4))
            : ticker;
    }
}
