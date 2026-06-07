using System.Threading.Channels;
using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Application.Processing;
using Indigo.Domain.Entities;

namespace Indigo.Application.Tests;

public sealed class TickBatchWriterTests
{
    [Fact]
    public async Task RunAsync_SavesBatch_WhenBatchSizeIsReached()
    {
        var input = Channel.CreateUnbounded<NormalizedTick>();
        var repository = new CapturingTickRepository();
        var metrics = new ProcessingMetrics();
        var options = new ProcessingOptions
        {
            BatchSize = 2,
            FlushInterval = TimeSpan.FromSeconds(30)
        };

        var writer = new TickBatchWriter(input.Reader, repository, metrics, options);
        var writerTask = writer.RunAsync(CancellationToken.None);

        await input.Writer.WriteAsync(TestTicks.Create(ticker: "BTCUSDT"));
        await input.Writer.WriteAsync(TestTicks.Create(ticker: "ETHUSDT"));
        input.Writer.Complete();

        await writerTask;

        Assert.Single(repository.SavedBatches);
        Assert.Equal(2, repository.SavedBatches[0].Count);
        Assert.Equal(2, metrics.Snapshot().Stored);
        Assert.Equal(1, metrics.Snapshot().BatchesSaved);
    }

    [Fact]
    public async Task RunAsync_FlushesRemainingTicks_WhenInputCompletes()
    {
        var input = Channel.CreateUnbounded<NormalizedTick>();
        var repository = new CapturingTickRepository();
        var metrics = new ProcessingMetrics();
        var options = new ProcessingOptions
        {
            BatchSize = 100,
            FlushInterval = TimeSpan.FromSeconds(30)
        };

        var writer = new TickBatchWriter(input.Reader, repository, metrics, options);
        var writerTask = writer.RunAsync(CancellationToken.None);

        await input.Writer.WriteAsync(TestTicks.Create());
        input.Writer.Complete();

        await writerTask;

        Assert.Single(repository.SavedBatches);
        Assert.Single(repository.SavedBatches[0]);
    }

    private sealed class CapturingTickRepository : ITickRepository
    {
        public List<IReadOnlyCollection<NormalizedTick>> SavedBatches { get; } = [];

        public Task SaveBatchAsync(
            IReadOnlyCollection<NormalizedTick> ticks,
            CancellationToken cancellationToken)
        {
            SavedBatches.Add(ticks.ToArray());
            return Task.CompletedTask;
        }
    }
}
