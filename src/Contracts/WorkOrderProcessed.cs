namespace AsyncMessagingDemo.Contracts;

/// <summary>
/// Event published by the Integration Service after a work order has been
/// processed by the downstream subsystems (ERP, reporting, notifications, assets).
/// The Work Order API consumes this to update the visible status.
/// </summary>
public record WorkOrderProcessed
{
    public string WorkOrderId { get; init; } = default!;

    /// <summary>Completed or Failed.</summary>
    public string Status { get; init; } = default!;

    public string[] ProcessedBy { get; init; } = Array.Empty<string>();
    public string Message { get; init; } = "";
    public DateTimeOffset ProcessedAtUtc { get; init; }
    public string CorrelationId { get; init; } = default!;
}
