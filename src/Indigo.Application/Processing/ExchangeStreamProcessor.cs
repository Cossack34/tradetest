using System.Threading.Channels;
using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Indigo.Application.Processing;

public sealed class ExchangeStreamProcessor
{
    private readonly IExchangeClientFactory _clientFactory;
    private readonly ChannelWriter<RawExchangeMessage> _output;
    private readonly IProcessingMetrics _metrics;
    private readonly ILogger<ExchangeStreamProcessor> _logger;

    public ExchangeStreamProcessor(
        IExchangeClientFactory clientFactory,
        ChannelWriter<RawExchangeMessage> output,
        IProcessingMetrics metrics,
        ILogger<ExchangeStreamProcessor> logger)
    {
        _clientFactory = clientFactory;
        _output = output;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task RunAsync(IEnumerable<ExchangeOptions> exchanges, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(exchanges);

        var enabledExchanges = exchanges.Where(x => x.Enabled).ToArray();
        foreach (var exchange in enabledExchanges)
        {
            exchange.Validate();
        }

        var tasks = enabledExchanges.Select(exchange => RunExchangeAsync(exchange, cancellationToken));

        try
        {
            await Task.WhenAll(tasks);
            _output.TryComplete();
        }
        catch (Exception ex)
        {
            _output.TryComplete(ex);
            throw;
        }
    }

    private async Task RunExchangeAsync(ExchangeOptions exchange, CancellationToken cancellationToken)
    {
        var client = _clientFactory.Create(exchange);
        _logger.LogInformation("Starting exchange stream {ExchangeName} from {Url}", exchange.Name, exchange.Url);

        try
        {
            await foreach (var message in client.StreamAsync(cancellationToken))
            {
                await _output.WriteAsync(message, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _metrics.MarkFailed();
            _logger.LogError(ex, "Exchange stream {ExchangeName} failed", exchange.Name);
            throw;
        }
        finally
        {
            _logger.LogInformation("Exchange stream {ExchangeName} stopped", exchange.Name);
        }
    }
}
