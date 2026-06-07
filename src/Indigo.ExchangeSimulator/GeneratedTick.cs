namespace Indigo.ExchangeSimulator;

public sealed record GeneratedTick(
    string Ticker,
    decimal Price,
    decimal Volume,
    DateTimeOffset TimestampUtc);
