namespace Indigo.ExchangeSimulator;

public sealed class ExchangeSimulatorOptions
{
    public int TicksPerSecondPerExchange { get; init; } = 25;

    public double DuplicateProbability { get; init; } = 0.03;

    public int DisconnectAfterMessages { get; init; } = 750;

    public decimal MaxPriceMovePercent { get; init; } = 0.001m;

    public string[] Tickers { get; init; } = [];

    public void Validate()
    {
        if (TicksPerSecondPerExchange <= 0)
        {
            throw new InvalidOperationException("Ticks per second per exchange must be positive.");
        }

        if (DuplicateProbability is < 0 or > 1)
        {
            throw new InvalidOperationException("Duplicate probability must be between 0 and 1.");
        }

        if (DisconnectAfterMessages < 0)
        {
            throw new InvalidOperationException("Disconnect after messages cannot be negative.");
        }

        if (MaxPriceMovePercent <= 0)
        {
            throw new InvalidOperationException("Max price move percent must be positive.");
        }

        if (Tickers.Length == 0 || Tickers.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("At least one ticker must be configured.");
        }
    }
}
