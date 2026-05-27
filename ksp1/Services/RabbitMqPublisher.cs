using System.Text;
using RabbitMQ.Client;

namespace ksp1.Services
{
    public interface IRabbitMqPublisher
    {
        Task PublishAsync(string eventName, object payload);
    }

    public class RabbitMqPublisher : IRabbitMqPublisher
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<RabbitMqPublisher> _logger;

        public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public Task PublishAsync(string eventName, object payload)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
                    UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
                    Password = _configuration["RabbitMQ:Password"] ?? "guest",
                    VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/"
                };

                if (int.TryParse(_configuration["RabbitMQ:Port"], out var port))
                {
                    factory.Port = port;
                }

                using var connection = factory.CreateConnection();
                using var channel = connection.CreateModel();

                const string exchangeName = "ksp1.events";
                channel.ExchangeDeclare(exchangeName, ExchangeType.Fanout, durable: true, autoDelete: false);

                var body = Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(new
                {
                    EventName = eventName,
                    Payload = payload,
                    CreatedAt = DateTimeOffset.UtcNow
                }));

                var properties = channel.CreateBasicProperties();
                properties.Persistent = true;
                properties.ContentType = "application/json";

                channel.BasicPublish(exchangeName, routingKey: string.Empty, basicProperties: properties, body: body);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ event publish edilemedi: {EventName}", eventName);
            }

            return Task.CompletedTask;
        }
    }
}
