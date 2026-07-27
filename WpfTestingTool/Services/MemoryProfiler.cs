using System.Diagnostics;

namespace WpfTestingTool.Services;

public class MemoryProfiler
{
    private Process _currentProcess;

    public MemoryProfiler()
    {
        _currentProcess = Process.GetCurrentProcess();
    }

    public MemorySnapshot TakeSnapshot(string? url = null, string? method = null)
    {
        _currentProcess.Refresh();

        return new MemorySnapshot
        {
            Timestamp = DateTime.Now,
            WorkingSet = _currentProcess.WorkingSet64,
            PrivateMemory = _currentProcess.PrivateMemorySize64,
            ManagedMemory = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            Url = url,
            Method = method
        };
    }

    public RequestMemoryUsage MeasureRequestMemory(Func<Task> requestAction, string url, string method)
    {
        return MeasureRequestMemoryAsync(requestAction, url, method).GetAwaiter().GetResult();
    }

    public async Task<RequestMemoryUsage> MeasureRequestMemoryAsync(Func<Task> requestAction, string url, string method)
    {
        // Force GC before measurement for accurate results
        ForceGarbageCollection();
        await Task.Delay(100); // Let GC settle

        var beforeSnapshot = TakeSnapshot(url, method);

        // Execute the request
        await requestAction();

        var afterSnapshot = TakeSnapshot(url, method);

        return new RequestMemoryUsage
        {
            Timestamp = beforeSnapshot.Timestamp,
            Url = url,
            Method = method,
            MemoryBefore = beforeSnapshot.ManagedMemory,
            MemoryAfter = afterSnapshot.ManagedMemory,
            MemoryDelta = afterSnapshot.ManagedMemory - beforeSnapshot.ManagedMemory,
            WorkingSetBefore = beforeSnapshot.WorkingSet,
            WorkingSetAfter = afterSnapshot.WorkingSet,
            WorkingSetDelta = afterSnapshot.WorkingSet - beforeSnapshot.WorkingSet,
            Gen0CollectionsBefore = beforeSnapshot.Gen0Collections,
            Gen0CollectionsAfter = afterSnapshot.Gen0Collections,
            Gen1CollectionsBefore = beforeSnapshot.Gen1Collections,
            Gen1CollectionsAfter = afterSnapshot.Gen1Collections,
            Gen2CollectionsBefore = beforeSnapshot.Gen2Collections,
            Gen2CollectionsAfter = afterSnapshot.Gen2Collections
        };
    }

    public void ForceGarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}

public record MemorySnapshot
{
    public int Id { get; init; }
    public DateTime Timestamp { get; init; }
    public long WorkingSet { get; init; }
    public long PrivateMemory { get; init; }
    public long ManagedMemory { get; init; }
    public int Gen0Collections { get; init; }
    public int Gen1Collections { get; init; }
    public int Gen2Collections { get; init; }
    public string? Url { get; init; }
    public string? Method { get; init; }

    public string WorkingSetFormatted => $"{WorkingSet / 1024.0 / 1024.0:F2} MB";
    public string ManagedMemoryFormatted => $"{ManagedMemory / 1024.0 / 1024.0:F2} MB";
    public string PrivateMemoryFormatted => $"{PrivateMemory / 1024.0 / 1024.0:F2} MB";
    public string RequestInfo => string.IsNullOrEmpty(Url) ? "General Snapshot" : $"{Method} {Url}";
}

public record RequestMemoryUsage
{
    public int Id { get; init; }
    public DateTime Timestamp { get; init; }
    public string Url { get; init; } = string.Empty;
    public string Method { get; init; } = string.Empty;

    // Managed Memory
    public long MemoryBefore { get; init; }
    public long MemoryAfter { get; init; }
    public long MemoryDelta { get; init; }

    // Working Set
    public long WorkingSetBefore { get; init; }
    public long WorkingSetAfter { get; init; }
    public long WorkingSetDelta { get; init; }

    // GC Collections
    public int Gen0CollectionsBefore { get; init; }
    public int Gen0CollectionsAfter { get; init; }
    public int Gen1CollectionsBefore { get; init; }
    public int Gen1CollectionsAfter { get; init; }
    public int Gen2CollectionsBefore { get; init; }
    public int Gen2CollectionsAfter { get; init; }

    // Formatted properties
    public string MemoryDeltaFormatted => $"{MemoryDelta / 1024.0 / 1024.0:F2} MB";
    public string WorkingSetDeltaFormatted => $"{WorkingSetDelta / 1024.0 / 1024.0:F2} MB";
    public string MemoryBeforeFormatted => $"{MemoryBefore / 1024.0 / 1024.0:F2} MB";
    public string MemoryAfterFormatted => $"{MemoryAfter / 1024.0 / 1024.0:F2} MB";

    public string GCImpact =>
        (Gen0CollectionsAfter - Gen0CollectionsBefore) > 0 ||
        (Gen1CollectionsAfter - Gen1CollectionsBefore) > 0 ||
        (Gen2CollectionsAfter - Gen2CollectionsBefore) > 0
        ? "⚠️ GC Triggered"
        : "✅ No GC";

    public int TotalGCCollections =>
        (Gen0CollectionsAfter - Gen0CollectionsBefore) +
        (Gen1CollectionsAfter - Gen1CollectionsBefore) +
        (Gen2CollectionsAfter - Gen2CollectionsBefore);
}