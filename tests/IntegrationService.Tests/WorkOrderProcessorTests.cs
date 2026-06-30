using AsyncMessagingDemo.Contracts;
using IntegrationService;
using Xunit;

namespace IntegrationService.Tests;

public class WorkOrderProcessorTests
{
    private readonly WorkOrderProcessor _processor = new();

    private static WorkOrderCreated NewOrder(string serviceType) => new()
    {
        WorkOrderId = "WO-TEST01",
        CustomerId = "CUST-1001",
        ServiceType = serviceType,
        Description = "Unit under test",
        Priority = "Normal",
        CreatedAtUtc = DateTimeOffset.UtcNow,
        CorrelationId = "corr-123"
    };

    [Fact]
    public void Process_NormalOrder_ReturnsCompletedAndFansOutToAllSubsystems()
    {
        var result = _processor.Process(NewOrder("HVAC repair"));

        Assert.Equal("Completed", result.Status);
        Assert.Equal("WO-TEST01", result.WorkOrderId);
        Assert.Equal("corr-123", result.CorrelationId);
        Assert.Equal(WorkOrderProcessor.Subsystems, result.ProcessedBy);
    }

    [Theory]
    [InlineData("FAIL")]
    [InlineData("fail-erp")]
    [InlineData("Emergency FAIL job")]
    public void Process_FailingServiceType_Throws(string serviceType)
    {
        Assert.Throws<InvalidOperationException>(() => _processor.Process(NewOrder(serviceType)));
    }

    [Fact]
    public void Process_PreservesCorrelationId()
    {
        var order = NewOrder("Inspection") with { CorrelationId = "trace-xyz" };

        var result = _processor.Process(order);

        Assert.Equal("trace-xyz", result.CorrelationId);
    }
}
