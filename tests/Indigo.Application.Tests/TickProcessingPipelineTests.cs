using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;
using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Application.Processing;
using Indigo.Domain.Entities;
using Indigo.Domain.Enums;

namespace Indigo.Application.Tests;

public sealed class TickProcessingPipelineTests
{
    [Fact]
    public async Task ProcessAsync_WritesNormalizedTick_WhenMessageIsValidAndUnique()
    {
        var output = Channel.CreateUnbounded<NormalizedTick>();
        var metrics = new ProcessingMetrics();
        var pipeline = CreatePipeline(output.Writer, metrics);
        var message = TestTicks.CreateRawMessage();

        await pipeline.ProcessAsync(message, CancellationToken.None);

        Assert.True(output.Reader.TryRead(out var written));
        Assert.Equal("BTCUSDT", written.Ticker);

        var snapshot = metrics.Snapshot();
        Assert.Equal(1, snapshot.Received);
        Assert.Equal(1, snapshot.Normalized);
        Assert.Equal(1, snapshot.Processed);
        Assert.Equal(0, snapshot.Duplicates);
        Assert.Equal(0, snapshot.Failed);
    }

    [Fact]
    public async Task ProcessAsync_DoesNotWriteDuplicateTick()
    {
        var output = Channel.CreateUnbounded<NormalizedTick>();
        var metrics = new ProcessingMetrics();
        var pipeline = CreatePipeline(output.Writer, metrics);
        var message = TestTicks.CreateRawMessage();

        await pipeline.ProcessAsync(message, CancellationToken.None);
        await pipeline.ProcessAsync(message, CancellationToken.None);

        Assert.True(output.Reader.TryRead(out _));
        Assert.False(output.Reader.TryRead(out _));

        var snapshot = metrics.Snapshot();
        Assert.Equal(2, snapshot.Received);
        Assert.Equal(2, snapshot.Normalized);
        Assert.Equal(1, snapshot.Processed);
        Assert.Equal(1, snapshot.Duplicates);
    }

    [Fact]
    public async Task ProcessAsync_MarksFailed_WhenNormalizerForFormatIsMissing()
    {
        var output = Channel.CreateUnbounded<NormalizedTick>();
        var metrics = new ProcessingMetrics();
        var pipeline = new TickProcessingPipeline(
            [],
            new InMemoryTickDeduplicator(new ProcessingOptions()),
            output.Writer,
            metrics);

        await pipeline.ProcessAsync(TestTicks.CreateRawMessage(), CancellationToken.None);

        Assert.False(output.Reader.TryRead(out _));
        Assert.Equal(1, metrics.Snapshot().Failed);
    }

    private static TickProcessingPipeline CreatePipeline(
        ChannelWriter<NormalizedTick> output,
        ProcessingMetrics metrics)
    {
        return new TickProcessingPipeline(
            [new StaticTickNormalizer()],
            new InMemoryTickDeduplicator(new ProcessingOptions()),
            output,
            metrics);
    }

    private sealed class StaticTickNormalizer : ITickNormalizer
    {
        public ExchangeMessageFormat Format => ExchangeMessageFormat.Alpha;

        public bool TryNormalize(RawExchangeMessage message, [NotNullWhen(true)] out NormalizedTick? tick)
        {
            tick = TestTicks.Create(
                source: message.Source,
                receivedAtUtc: message.ReceivedAtUtc,
                rawPayload: message.Payload);

            return true;
        }
    }
}
