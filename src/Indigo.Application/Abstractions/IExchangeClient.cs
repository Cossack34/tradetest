using Indigo.Domain.Entities;

namespace Indigo.Application.Abstractions;

public interface IExchangeClient
{
    string Source { get; }

    IAsyncEnumerable<RawExchangeMessage> StreamAsync(CancellationToken cancellationToken);
}
