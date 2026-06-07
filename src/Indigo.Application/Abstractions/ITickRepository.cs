using Indigo.Domain.Entities;

namespace Indigo.Application.Abstractions;

public interface ITickRepository
{
    Task SaveBatchAsync(IReadOnlyCollection<NormalizedTick> ticks, CancellationToken cancellationToken);
}
