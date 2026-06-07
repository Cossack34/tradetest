namespace Indigo.ExchangeSimulator;

public sealed class SimulatedMarketState
{
    private readonly Dictionary<string, decimal> _prices;
    private readonly string[] _tickers;
    private readonly ExchangeSimulatorOptions _options;

    public SimulatedMarketState(ExchangeSimulatorOptions options)
    {
        _options = options;
        _tickers = options.Tickers
            .Select(ticker => ticker.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _prices = _tickers.ToDictionary(
            ticker => ticker,
            GetInitialPrice,
            StringComparer.OrdinalIgnoreCase);
    }

    public GeneratedTick NextTick()
    {
        var ticker = _tickers[Random.Shared.Next(_tickers.Length)];
        var currentPrice = _prices[ticker];
        var movement = GetRandomDecimal(-_options.MaxPriceMovePercent, _options.MaxPriceMovePercent);
        var nextPrice = Math.Max(0.0001m, currentPrice + currentPrice * movement);

        nextPrice = decimal.Round(nextPrice, 4);
        _prices[ticker] = nextPrice;

        return new GeneratedTick(
            ticker,
            nextPrice,
            decimal.Round(GetRandomDecimal(0.01m, 5m), 6),
            DateTimeOffset.UtcNow);
    }

    private static decimal GetInitialPrice(string ticker)
    {
        return ticker switch
        {
            "BTCUSDT" => 68000m,
            "ETHUSDT" => 3500m,
            "SOLUSDT" => 160m,
            "XRPUSDT" => 0.55m,
            _ => 100m
        };
    }

    private static decimal GetRandomDecimal(decimal min, decimal max)
    {
        var sample = (decimal)Random.Shared.NextDouble();
        return min + sample * (max - min);
    }
}
