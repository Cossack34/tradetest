using Indigo.Application.Configuration;
using Indigo.Application.Processing;

namespace Indigo.Application.Tests;

public sealed class InMemoryTickDeduplicatorTests
{
    [Fact]
    public void IsDuplicate_ReturnsFalseForFirstTick_AndTrueForSameTick()
    {
        var deduplicator = new InMemoryTickDeduplicator(new ProcessingOptions());
        var tick = TestTicks.Create();

        var firstResult = deduplicator.IsDuplicate(tick);
        var secondResult = deduplicator.IsDuplicate(tick);

        Assert.False(firstResult);
        Assert.True(secondResult);
    }

    [Fact]
    public void IsDuplicate_ReturnsFalseForDifferentTimestamp()
    {
        var deduplicator = new InMemoryTickDeduplicator(new ProcessingOptions());
        var tick = TestTicks.Create();
        var nextTick = tick with { TimestampUtc = tick.TimestampUtc.AddMilliseconds(1) };

        deduplicator.IsDuplicate(tick);
        var result = deduplicator.IsDuplicate(nextTick);

        Assert.False(result);
    }
}
