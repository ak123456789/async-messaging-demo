using AsyncMessagingDemo.Contracts;

namespace IntegrationService;

/// <summary>
/// The pure business logic for processing a work order. It is deliberately free
/// of any messaging concerns so it can be unit tested in isolation.
/// </summary>
public class WorkOrderProcessor
{
    /// <summary>Downstream subsystems a work order is fanned out to.</summary>
    public static readonly string[] Subsystems = { "ERP", "Reporting", "Notifications", "Asset Management" };

    public WorkOrderProcessed Process(WorkOrderCreated order)
    {
        // Demo hook: a service type containing "FAIL" simulates a downstream
        // rejection. The caller turns this into a dead-lettered message.
        if (order.ServiceType.Contains("FAIL", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"ERP rejected work order {order.WorkOrderId} (service type '{order.ServiceType}').");
        }

        return new WorkOrderProcessed
        {
            WorkOrderId = order.WorkOrderId,
            Status = "Completed",
            ProcessedBy = Subsystems,
            Message = $"Work order routed to {string.Join(", ", Subsystems)}.",
            ProcessedAtUtc = DateTimeOffset.UtcNow,
            CorrelationId = order.CorrelationId
        };
    }
}
