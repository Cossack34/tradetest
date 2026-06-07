using Indigo.Domain.Entities;

namespace Indigo.Application.Abstractions;

public interface ITickDeduplicator
{
    bool IsDuplicate(NormalizedTick tick);
}
