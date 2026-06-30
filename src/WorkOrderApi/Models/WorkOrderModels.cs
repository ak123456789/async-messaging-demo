namespace WorkOrderApi.Models;

public record CreateWorkOrderRequest
{
    public string? CustomerId { get; init; }
    public string? ServiceType { get; init; }
    public string? Description { get; init; }
    public string? Priority { get; init; }
}

/// <summary>The current view of a work order as it moves through the queue.</summary>
public class WorkOrderRecord
{
    public string WorkOrderId { get; set; } = default!;
    public string CustomerId { get; set; } = default!;
    public string ServiceType { get; set; } = default!;
    public string Description { get; set; } = "";
    public string Priority { get; set; } = "Normal";

    /// <summary>Queued, Processing, Completed, or Failed.</summary>
    public string Status { get; set; } = "Queued";

    public string[] ProcessedBy { get; set; } = Array.Empty<string>();
    public string? Message { get; set; }
    public string CorrelationId { get; set; } = default!;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ProcessedAtUtc { get; set; }
}
