using Indigo.Application.Abstractions;

namespace Indigo.Application.Processing;

public sealed record ProcessingMetricsSnapshot(
    long Received,
    long Normalized,
    long Processed,
    long Duplicates,
    long Failed,
    long Stored,
    long BatchesSaved);

public sealed class ProcessingMetrics : IProcessingMetrics
{
    private long _received;
    private long _normalized;
    private long _processed;
    private long _duplicates;
    private long _failed;
    private long _stored;
    private long _batchesSaved;

    public void MarkReceived()
    {
        Interlocked.Increment(ref _received);
    }

    public void MarkNormalized()
    {
        Interlocked.Increment(ref _normalized);
    }

    public void MarkProcessed()
    {
        Interlocked.Increment(ref _processed);
    }

    public void MarkDuplicate()
    {
        Interlocked.Increment(ref _duplicates);
    }

    public void MarkFailed()
    {
        Interlocked.Increment(ref _failed);
    }

    public void MarkStored(int count)
    {
        if (count <= 0)
        {
            return;
        }

        Interlocked.Add(ref _stored, count);
    }

    public void MarkBatchSaved()
    {
        Interlocked.Increment(ref _batchesSaved);
    }

    public ProcessingMetricsSnapshot Snapshot()
    {
        return new ProcessingMetricsSnapshot(
            Interlocked.Read(ref _received),
            Interlocked.Read(ref _normalized),
            Interlocked.Read(ref _processed),
            Interlocked.Read(ref _duplicates),
            Interlocked.Read(ref _failed),
            Interlocked.Read(ref _stored),
            Interlocked.Read(ref _batchesSaved));
    }
}
