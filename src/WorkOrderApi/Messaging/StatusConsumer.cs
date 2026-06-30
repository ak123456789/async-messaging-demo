using System.Text.Json;
using AsyncMessagingDemo.Contracts;
using AsyncMessagingDemo.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using WorkOrderApi.Services;

namespace WorkOrderApi.Messaging;

/// <summary>
/// Background consumer that listens for work-order-processed events and updates
/// the local store. This is how the API learns the outcome of async processing.
/// </summary>
public class StatusConsumer : BackgroundService
{
    private readonly RabbitMqConnection _connection;
    private readonly WorkOrderStore _store;
    private readonly ILogger<StatusConsumer> _logger;
    private IModel? _channel;

    public StatusConsumer(RabbitMqConnection connection, WorkOrderStore store, ILogger<StatusConsumer> logger)
    {
        _connection = connection;
        _store = store;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = _connection.CreateChannel();
        TopologyInstaller.Declare(_channel);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += OnReceived;
        _channel.BasicConsume(MessagingTopology.ProcessedQueue, autoAck: false, consumer);
        _logger.LogInformation("Listening for work-order-processed events.");
        return Task.CompletedTask;
    }

    private Task OnReceived(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            var evt = JsonSerializer.Deserialize<WorkOrderProcessed>(ea.Body.Span);
            if (evt is not null)
            {
                _store.ApplyProcessed(evt.WorkOrderId, evt.Status, evt.ProcessedBy, evt.Message, evt.ProcessedAtUtc);
                _logger.LogInformation("Work order {Id} -> {Status}.", evt.WorkOrderId, evt.Status);
            }

            _channel!.BasicAck(ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to handle a processed event.");
            _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
        }

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
