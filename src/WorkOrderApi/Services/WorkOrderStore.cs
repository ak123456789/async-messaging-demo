using System.Collections.Concurrent;
using WorkOrderApi.Models;

namespace WorkOrderApi.Services;

/// <summary>
/// In-memory store of work orders. A real system would use a database; this is
/// enough to show status moving from Queued to Completed/Failed asynchronously.
/// </summary>
public class WorkOrderStore
{
    private readonly ConcurrentDictionary<string, WorkOrderRecord> _store = new();

    public void Add(WorkOrderRecord record) => _store[record.WorkOrderId] = record;

    public WorkOrderRecord? Get(string id) => _store.TryGetValue(id, out var record) ? record : null;

    public IReadOnlyList<WorkOrderRecord> All() =>
        _store.Values.OrderByDescending(r => r.CreatedAtUtc).ToList();

    public void ApplyProcessed(string id, string status, string[] processedBy, string message, DateTimeOffset processedAtUtc)
    {
        if (_store.TryGetValue(id, out var record))
        {
            record.Status = status;
            record.ProcessedBy = processedBy;
            record.Message = message;
            record.ProcessedAtUtc = processedAtUtc;
        }
    }
}
