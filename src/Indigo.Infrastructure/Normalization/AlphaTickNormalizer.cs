using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Indigo.Application.Abstractions;
using Indigo.Domain.Entities;
using Indigo.Domain.Enums;

namespace Indigo.Infrastructure.Normalization;

public sealed class AlphaTickNormalizer : ITickNormalizer
{
    public ExchangeMessageFormat Format => ExchangeMessageFormat.Alpha;

    public bool TryNormalize(RawExchangeMessage message, [NotNullWhen(true)] out NormalizedTick? tick)
    {
        tick = null;

        if (message.Format != Format)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(message.Payload);
            var root = document.RootElement;

            if (!JsonTickReader.TryGetString(root, "symbol", out var ticker)
                || !JsonTickReader.TryGetDecimal(root, "price", out var price)
                || !JsonTickReader.TryGetDecimal(root, "qty", out var volume)
                || !JsonTickReader.TryGetDateTimeOffset(root, "ts", out var timestamp))
            {
                return false;
            }

            tick = new NormalizedTick(
                message.Source,
                ticker,
                price,
                volume,
                timestamp,
                message.ReceivedAtUtc,
                message.Payload);

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
