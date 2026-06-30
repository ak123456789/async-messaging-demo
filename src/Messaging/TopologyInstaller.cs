using AsyncMessagingDemo.Contracts;
using RabbitMQ.Client;

namespace AsyncMessagingDemo.Messaging;

/// <summary>
/// Declares the durable exchanges and queues. Declarations are idempotent, so
/// every service can safely call this on startup.
/// </summary>
public static class TopologyInstaller
{
    public static void Declare(IModel channel)
    {
        channel.ExchangeDeclare(MessagingTopology.Exchange, ExchangeType.Direct, durable: true);
        channel.ExchangeDeclare(MessagingTopology.DeadLetterExchange, ExchangeType.Fanout, durable: true);

        // Poison messages from the "created" queue are routed here for inspection.
        channel.QueueDeclare(MessagingTopology.DeadLetterQueue, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(MessagingTopology.DeadLetterQueue, MessagingTopology.DeadLetterExchange, routingKey: "");

        // Work waiting to be processed by the Integration Service.
        var createdArgs = new Dictionary<string, object>
        {
            ["x-dead-letter-exchange"] = MessagingTopology.DeadLetterExchange
        };
        channel.QueueDeclare(MessagingTopology.CreatedQueue, durable: true, exclusive: false, autoDelete: false, arguments: createdArgs);
        channel.QueueBind(MessagingTopology.CreatedQueue, MessagingTopology.Exchange, MessagingTopology.CreatedRoutingKey);

        // Status updates flowing back to the Work Order API.
        channel.QueueDeclare(MessagingTopology.ProcessedQueue, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(MessagingTopology.ProcessedQueue, MessagingTopology.Exchange, MessagingTopology.ProcessedRoutingKey);
    }
}
