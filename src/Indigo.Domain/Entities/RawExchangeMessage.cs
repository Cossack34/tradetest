using Indigo.Domain.Enums;

namespace Indigo.Domain.Entities;

public sealed record RawExchangeMessage(
    string Source,
    ExchangeMessageFormat Format,
    string Payload,
    DateTimeOffset ReceivedAtUtc)
{
    public string Source { get; init; } = RequireNonEmpty(Source, nameof(Source));

    public ExchangeMessageFormat Format { get; init; } = Format;

    public string Payload { get; init; } = RequireNonEmpty(Payload, nameof(Payload));

    public DateTimeOffset ReceivedAtUtc { get; init; } = ReceivedAtUtc.ToUniversalTime();

    private static string RequireNonEmpty(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be empty.", parameterName);
        }

        return value.Trim();
    }
}
