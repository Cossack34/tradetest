using System.Threading.Channels;
using Indigo.Domain.Entities;

namespace Indigo.Application.Processing;

public sealed class RawTickProcessor
{
    private readonly ChannelReader<RawExchangeMessage> _input;
    private readonly TickProcessingPipeline _pipeline;

    public RawTickProcessor(
        ChannelReader<RawExchangeMessage> input,
        TickProcessingPipeline pipeline)
    {
        _input = input;
        _pipeline = pipeline;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var message in _input.ReadAllAsync(cancellationToken))
            {
                await _pipeline.ProcessAsync(message, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }
}
