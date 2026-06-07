using Indigo.Application.Processing;

namespace Indigo.Application.Abstractions;

public interface IProcessingMetrics
{
    void MarkReceived();

    void MarkNormalized();

    void MarkProcessed();

    void MarkDuplicate();

    void MarkFailed();

    void MarkStored(int count);

    void MarkBatchSaved();

    ProcessingMetricsSnapshot Snapshot();
}
