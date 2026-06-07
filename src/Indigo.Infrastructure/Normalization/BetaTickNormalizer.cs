using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Indigo.Application.Abstractions;
using Indigo.Domain.Entities;
using Indigo.Domain.Enums;

namespace Indigo.Infrastructure.Normalization;

public sealed class BetaTickNormalizer : ITickNormalizer
{
    public ExchangeMessageFormat Format => ExchangeMessageFormat.Beta;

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

            if (!JsonTickReader.TryGetString(root, "ticker", out var ticker)
                || !JsonTickReader.TryGetDecimal(root, "last", out var price)
                || !JsonTickReader.TryGetDecimal(root, "volume", out var volume)
                || !JsonTickReader.TryGetUnixMilliseconds(root, "timestamp", out var timestamp))
            {
                return false;
            }

            tick = new NormalizedTick(
                message.Source,
                ticker.Replace("-", string.Empty, StringComparison.Ordinal),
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
