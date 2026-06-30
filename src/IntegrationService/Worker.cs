using System.Text.Json;
using AsyncMessagingDemo.Contracts;
using AsyncMessagingDemo.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace IntegrationService;

/// <summary>
/// Consumes work-order-created messages, simulates the downstream integration
/// work, and publishes a work-order-processed status event. Messages that fail
/// to process are dead-lettered rather than lost.
/// </summary>
public class Worker : BackgroundService
{
    private readonly RabbitMqConnection _connection;
    private readonly MessagePublisher _publisher;
    private readonly WorkOrderProcessor _processor;
    private readonly ILogger<Worker> _logger;
    private IModel? _channel;

    public Worker(RabbitMqConnection connection, MessagePublisher publisher,
        WorkOrderProcessor processor, ILogger<Worker> logger)
    {
        _connection = connection;
        _publisher = publisher;
        _processor = processor;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = _connection.CreateChannel();
        TopologyInstaller.Declare(_channel);
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 5, global: false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += OnReceived;
        _channel.BasicConsume(MessagingTopology.CreatedQueue, autoAck: false, consumer);
        _logger.LogInformation("Integration Service is consuming work orders.");
        return Task.CompletedTask;
    }

    private async Task OnReceived(object sender, BasicDeliverEventArgs ea)
    {
        WorkOrderCreated? order = null;
        try
        {
            order = JsonSerializer.Deserialize<WorkOrderCreated>(ea.Body.Span);
            if (order is null)
            {
                _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            _logger.LogInformation("Processing {Id} ({Type}) [correlation {CorrelationId}].",
                order.WorkOrderId, order.ServiceType, order.CorrelationId);

            // Let the UI know work has started before the (simulated) slow part.
            _publisher.Publish(MessagingTopology.ProcessedRoutingKey, new WorkOrderProcessed
            {
                WorkOrderId = order.WorkOrderId,
                Status = "Processing",
                ProcessedBy = Array.Empty<string>(),
                Message = "Picked up by the Integration Service.",
                ProcessedAtUtc = DateTimeOffset.UtcNow,
                CorrelationId = order.CorrelationId
            }, order.CorrelationId);

            // Simulate the time real downstream systems take. High priority is faster.
            var workSeconds = order.Priority.Equals("High", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
            await Task.Delay(TimeSpan.FromSeconds(workSeconds));

            var result = _processor.Process(order);
            _publisher.Publish(MessagingTopology.ProcessedRoutingKey, result, order.CorrelationId);
            _channel!.BasicAck(ea.DeliveryTag, multiple: false);
            _logger.LogInformation("Completed {Id}.", order.WorkOrderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process work order {Id}.", order?.WorkOrderId ?? "(unknown)");

            if (order is not null)
            {
                // Report the failure back so the UI can show it, then dead-letter
                // the original message for operators to inspect.
                var failed = new WorkOrderProcessed
                {
                    WorkOrderId = order.WorkOrderId,
                    Status = "Failed",
                    ProcessedBy = Array.Empty<string>(),
                    Message = ex.Message,
                    ProcessedAtUtc = DateTimeOffset.UtcNow,
                    CorrelationId = order.CorrelationId
                };

                try
                {
                    _publisher.Publish(MessagingTopology.ProcessedRoutingKey, failed, order.CorrelationId);
                }
                catch (Exception publishEx)
                {
                    _logger.LogError(publishEx, "Could not publish failure status for {Id}.", order.WorkOrderId);
                }
            }

            _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
