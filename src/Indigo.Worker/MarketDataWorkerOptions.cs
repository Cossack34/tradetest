using Indigo.Application.Configuration;

namespace Indigo.Worker;

public sealed class MarketDataWorkerOptions
{
    public ExchangeOptions[] Exchanges { get; init; } = [];

    public TimeSpan MetricsInterval { get; init; } = TimeSpan.FromSeconds(5);

    public void Validate()
    {
        if (Exchanges.Length == 0)
        {
            throw new InvalidOperationException("At least one exchange must be configured.");
        }

        foreach (var exchange in Exchanges)
        {
            exchange.Validate();
        }

        if (MetricsInterval <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("Metrics interval must be positive.");
        }
    }
}
