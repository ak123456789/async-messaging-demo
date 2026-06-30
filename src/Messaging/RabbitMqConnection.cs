using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace AsyncMessagingDemo.Messaging;

/// <summary>
/// Owns a single long-lived RabbitMQ connection. Connecting is retried because
/// the broker often takes a few seconds longer to start than the services.
/// </summary>
public sealed class RabbitMqConnection : IDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqConnection> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;

    public RabbitMqConnection(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnection> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public IConnection Connection
    {
        get
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            lock (_lock)
            {
                if (_connection is { IsOpen: true })
                {
                    return _connection;
                }

                _connection = CreateWithRetry();
                return _connection;
            }
        }
    }

    public IModel CreateChannel() => Connection.CreateModel();

    private IConnection CreateWithRetry()
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.Username,
            Password = _options.Password,
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true
        };

        const int maxAttempts = 15;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var connection = factory.CreateConnection("async-messaging-demo");
                _logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}.", _options.Host, _options.Port);
                return connection;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(5, attempt));
                _logger.LogWarning(
                    "RabbitMQ not ready (attempt {Attempt}/{Max}): {Reason}. Retrying in {Delay}s.",
                    attempt, maxAttempts, ex.Message, delay.TotalSeconds);
                Thread.Sleep(delay);
            }
        }
    }

    public void Dispose() => _connection?.Dispose();
}
