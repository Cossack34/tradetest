using System.Threading.Channels;
using Indigo.Application.Abstractions;
using Indigo.Domain.Entities;
using Indigo.Domain.Enums;

namespace Indigo.Application.Processing;

public sealed class TickProcessingPipeline
{
    private readonly IReadOnlyDictionary<ExchangeMessageFormat, ITickNormalizer> _normalizers;
    private readonly ITickDeduplicator _deduplicator;
    private readonly ChannelWriter<NormalizedTick> _output;
    private readonly IProcessingMetrics _metrics;

    public TickProcessingPipeline(
        IEnumerable<ITickNormalizer> normalizers,
        ITickDeduplicator deduplicator,
        ChannelWriter<NormalizedTick> output,
        IProcessingMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(normalizers);

        _normalizers = normalizers.ToDictionary(x => x.Format);
        _deduplicator = deduplicator;
        _output = output;
        _metrics = metrics;
    }

    public async Task ProcessAsync(RawExchangeMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        _metrics.MarkReceived();

        try
        {
            if (!_normalizers.TryGetValue(message.Format, out var normalizer))
            {
                _metrics.MarkFailed();
                return;
            }

            if (!normalizer.TryNormalize(message, out var tick))
            {
                _metrics.MarkFailed();
                return;
            }

            _metrics.MarkNormalized();

            if (_deduplicator.IsDuplicate(tick))
            {
                _metrics.MarkDuplicate();
                return;
            }

            await _output.WriteAsync(tick, cancellationToken);
            _metrics.MarkProcessed();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            _metrics.MarkFailed();
        }
    }
}
