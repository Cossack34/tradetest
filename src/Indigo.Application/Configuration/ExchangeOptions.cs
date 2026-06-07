using Indigo.Domain.Enums;

namespace Indigo.Application.Configuration;

public sealed class ExchangeOptions
{
    public required string Name { get; init; }

    public required string Url { get; init; }

    public ExchangeMessageFormat Format { get; init; }

    public bool Enabled { get; init; } = true;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new InvalidOperationException("Exchange name is required.");
        }

        if (!Uri.TryCreate(Url, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"Exchange '{Name}' has invalid URL.");
        }

        if (uri.Scheme is not "ws" and not "wss")
        {
            throw new InvalidOperationException($"Exchange '{Name}' URL must use ws or wss scheme.");
        }

        if (Format == ExchangeMessageFormat.Unknown)
        {
            throw new InvalidOperationException($"Exchange '{Name}' must have a known message format.");
        }
    }
}
