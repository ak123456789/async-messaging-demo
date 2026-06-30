using System.Text.Json;
using AsyncMessagingDemo.Contracts;
using RabbitMQ.Client;

namespace AsyncMessagingDemo.Messaging;

/// <summary>
/// Publishes typed messages as persistent JSON to the work-orders exchange.
/// A channel is not thread-safe, so publishes are serialized with a lock.
/// </summary>
public sealed class MessagePublisher : IDisposable
{
    private readonly RabbitMqConnection _connection;
    private readonly object _lock = new();
    private IModel? _channel;

    public MessagePublisher(RabbitMqConnection connection)
    {
        _connection = connection;
    }

    private IModel Channel
    {
        get
        {
            if (_channel is { IsOpen: true })
            {
                return _channel;
            }

            _channel = _connection.CreateChannel();
            TopologyInstaller.Declare(_channel);
            return _channel;
        }
    }

    public void Publish<T>(string routingKey, T message, string correlationId)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        lock (_lock)
        {
            var props = Channel.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";
            props.CorrelationId = correlationId;
            props.MessageId = Guid.NewGuid().ToString("N");
            Channel.BasicPublish(MessagingTopology.Exchange, routingKey, props, body);
        }
    }

    public void Dispose() => _channel?.Dispose();
}
