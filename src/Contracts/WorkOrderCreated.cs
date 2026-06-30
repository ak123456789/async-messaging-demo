namespace AsyncMessagingDemo.Contracts;

/// <summary>
/// Event published when a work order is accepted. Placed on the queue and
/// processed later by the Integration Service. This is the asynchronous handoff.
/// </summary>
public record WorkOrderCreated
{
    public string WorkOrderId { get; init; } = default!;
    public string CustomerId { get; init; } = default!;
    public string ServiceType { get; init; } = default!;
    public string Description { get; init; } = "";
    public string Priority { get; init; } = "Normal";
    public DateTimeOffset CreatedAtUtc { get; init; }
    public string CorrelationId { get; init; } = default!;
}
