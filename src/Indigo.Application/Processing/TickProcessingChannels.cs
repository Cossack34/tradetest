using System.Threading.Channels;
using Indigo.Application.Configuration;
using Indigo.Domain.Entities;

namespace Indigo.Application.Processing;

public sealed record TickProcessingChannels(
    Channel<RawExchangeMessage> RawMessages,
    Channel<NormalizedTick> NormalizedTicks);

public static class TickProcessingChannelsFactory
{
    public static TickProcessingChannels Create(ProcessingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        var rawMessages = Channel.CreateBounded<RawExchangeMessage>(
            new BoundedChannelOptions(options.RawChannelCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });

        var normalizedTicks = Channel.CreateBounded<NormalizedTick>(
            new BoundedChannelOptions(options.NormalizedChannelCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });

        return new TickProcessingChannels(rawMessages, normalizedTicks);
    }
}
