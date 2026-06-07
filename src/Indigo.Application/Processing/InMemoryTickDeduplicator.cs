using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Domain.Entities;
using Indigo.Domain.ValueObjects;

namespace Indigo.Application.Processing;

public sealed class InMemoryTickDeduplicator : ITickDeduplicator
{
    private readonly Dictionary<DeduplicationKey, DateTimeOffset> _seenAt = [];
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _window;
    private readonly object _sync = new();
    private DateTimeOffset _lastCleanupAt;

    public InMemoryTickDeduplicator(ProcessingOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        _window = options.DeduplicationWindow;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _lastCleanupAt = _timeProvider.GetUtcNow();
    }

    public bool IsDuplicate(NormalizedTick tick)
    {
        ArgumentNullException.ThrowIfNull(tick);

        var now = _timeProvider.GetUtcNow();

        lock (_sync)
        {
            CleanupIfNeeded(now);

            var key = tick.DeduplicationKey;
            if (_seenAt.ContainsKey(key))
            {
                return true;
            }

            _seenAt[key] = now;
            return false;
        }
    }

    private void CleanupIfNeeded(DateTimeOffset now)
    {
        if (now - _lastCleanupAt < _window)
        {
            return;
        }

        var expireBefore = now - _window;

        foreach (var item in _seenAt.Where(item => item.Value < expireBefore).ToArray())
        {
            _seenAt.Remove(item.Key);
        }

        _lastCleanupAt = now;
    }
}
