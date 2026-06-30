namespace AsyncMessagingDemo.Contracts;

/// <summary>
/// Names of the exchanges, queues, and routing keys shared by the producer and
/// the consumer. Keeping them in one place guarantees both sides agree.
/// </summary>
public static class MessagingTopology
{
    public const string Exchange = "workorders";
    public const string DeadLetterExchange = "workorders.dlx";

    public const string CreatedRoutingKey = "work-order.created";
    public const string ProcessedRoutingKey = "work-order.processed";

    public const string CreatedQueue = "work-order-created";
    public const string ProcessedQueue = "work-order-processed";
    public const string DeadLetterQueue = "work-order-dead";
}
