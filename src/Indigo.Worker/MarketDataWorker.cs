using Indigo.Application.Abstractions;
using Indigo.Application.Processing;
using Indigo.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace Indigo.Worker;

public sealed class MarketDataWorker : BackgroundService
{
    private readonly DatabaseInitializer _databaseInitializer;
    private readonly ExchangeStreamProcessor _exchangeStreamProcessor;
    private readonly RawTickProcessor _rawTickProcessor;
    private readonly TickBatchWriter _tickBatchWriter;
    private readonly TickProcessingChannels _channels;
    private readonly IProcessingMetrics _metrics;
    private readonly MarketDataWorkerOptions _options;
    private readonly ILogger<MarketDataWorker> _logger;

    public MarketDataWorker(
        DatabaseInitializer databaseInitializer,
        ExchangeStreamProcessor exchangeStreamProcessor,
        RawTickProcessor rawTickProcessor,
        TickBatchWriter tickBatchWriter,
        TickProcessingChannels channels,
        IProcessingMetrics metrics,
        IOptions<MarketDataWorkerOptions> options,
        ILogger<MarketDataWorker> logger)
    {
        _databaseInitializer = databaseInitializer;
        _exchangeStreamProcessor = exchangeStreamProcessor;
        _rawTickProcessor = rawTickProcessor;
        _tickBatchWriter = tickBatchWriter;
        _channels = channels;
        _metrics = metrics;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _options.Validate();

        await _databaseInitializer.InitializeAsync(stoppingToken);

        _logger.LogInformation(
            "Starting market data worker with {ExchangeCount} exchange(s)",
            _options.Exchanges.Length);

        var streamTask = _exchangeStreamProcessor.RunAsync(_options.Exchanges, stoppingToken);
        var rawProcessorTask = CompleteNormalizedChannelWhenRawProcessingStopsAsync(stoppingToken);
        var writerTask = _tickBatchWriter.RunAsync(stoppingToken);
        var metricsTask = ReportMetricsAsync(stoppingToken);

        await Task.WhenAll(streamTask, rawProcessorTask, writerTask, metricsTask);
    }

    private async Task CompleteNormalizedChannelWhenRawProcessingStopsAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _rawTickProcessor.RunAsync(stoppingToken);
            _channels.NormalizedTicks.Writer.TryComplete();
        }
        catch (Exception ex)
        {
            _channels.NormalizedTicks.Writer.TryComplete(ex);
            throw;
        }
    }

    private async Task ReportMetricsAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.MetricsInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var snapshot = _metrics.Snapshot();

                _logger.LogInformation(
                    "Ticks received={Received}, normalized={Normalized}, processed={Processed}, duplicates={Duplicates}, failed={Failed}, stored={Stored}, batches={BatchesSaved}",
                    snapshot.Received,
                    snapshot.Normalized,
                    snapshot.Processed,
                    snapshot.Duplicates,
                    snapshot.Failed,
                    snapshot.Stored,
                    snapshot.BatchesSaved);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
