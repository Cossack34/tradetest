using System.Threading.Channels;
using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Domain.Entities;

namespace Indigo.Application.Processing;

public sealed class TickBatchWriter
{
    private readonly ChannelReader<NormalizedTick> _input;
    private readonly ITickRepository _repository;
    private readonly IProcessingMetrics _metrics;
    private readonly ProcessingOptions _options;

    public TickBatchWriter(
        ChannelReader<NormalizedTick> input,
        ITickRepository repository,
        IProcessingMetrics metrics,
        ProcessingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        _input = input;
        _repository = repository;
        _metrics = metrics;
        _options = options;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var batch = new List<NormalizedTick>(_options.BatchSize);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                while (_input.TryRead(out var tick))
                {
                    batch.Add(tick);

                    if (batch.Count >= _options.BatchSize)
                    {
                        await FlushAsync(batch, cancellationToken);
                    }
                }

                using var idleTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                idleTimeout.CancelAfter(_options.FlushInterval);

                try
                {
                    if (!await _input.WaitToReadAsync(idleTimeout.Token))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    await FlushAsync(batch, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            await FlushAsync(batch, CancellationToken.None);
        }
    }

    private async Task FlushAsync(List<NormalizedTick> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return;
        }

        var ticks = batch.ToArray();
        batch.Clear();

        await _repository.SaveBatchAsync(ticks, cancellationToken);
        _metrics.MarkStored(ticks.Length);
        _metrics.MarkBatchSaved();
    }
}
