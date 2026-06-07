namespace Indigo.Application.Configuration;

public sealed class ProcessingOptions
{
    public int RawChannelCapacity { get; init; } = 10_000;

    public int NormalizedChannelCapacity { get; init; } = 10_000;

    public int BatchSize { get; init; } = 100;

    public TimeSpan FlushInterval { get; init; } = TimeSpan.FromSeconds(1);

    public TimeSpan DeduplicationWindow { get; init; } = TimeSpan.FromMinutes(1);

    public void Validate()
    {
        if (RawChannelCapacity <= 0)
        {
            throw new InvalidOperationException("Raw channel capacity must be positive.");
        }

        if (NormalizedChannelCapacity <= 0)
        {
            throw new InvalidOperationException("Normalized channel capacity must be positive.");
        }

        if (BatchSize <= 0)
        {
            throw new InvalidOperationException("Batch size must be positive.");
        }

        if (FlushInterval <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("Flush interval must be positive.");
        }

        if (DeduplicationWindow <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("Deduplication window must be positive.");
        }
    }
}
