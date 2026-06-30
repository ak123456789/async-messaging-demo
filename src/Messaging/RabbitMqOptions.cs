namespace AsyncMessagingDemo.Messaging;

/// <summary>Connection settings bound from the "RabbitMq" configuration section.</summary>
public class RabbitMqOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
}
