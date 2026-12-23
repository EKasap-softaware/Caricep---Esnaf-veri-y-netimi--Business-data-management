using System.Text;
using System.Threading.Channels;
using RabbitMQ.Client;

namespace ksp1.Services
{
    public interface IRabbitMqPublisher
    {
        Task PublishAsync(string eventName, object payload);
    }

    /// <summary>
    /// RabbitMQ:Uri (bulut RabbitMQ, örn. amqps://...) ya da RabbitMQ:HostName ayarlı değilse hiçbir şey yapmaz. Ayarlıysa mesajı kuyruğa atar ve
    /// arka planda gönderir; kullanıcı RabbitMQ bağlantısını beklemez.
    /// </summary>
    public class RabbitMqPublisher : IRabbitMqPublisher
    {
        private const string ExchangeName = "ksp1.events";

        private readonly IConfiguration _configuration;
        private readonly ILogger<RabbitMqPublisher> _logger;
        private readonly Channel<(string EventName, byte[] Body)>? _queue;
        private IConnection? _connection;
        private IModel? _channel;

        public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
        {
            _configuration = configuration;
            _logger = logger;

            if (string.IsNullOrWhiteSpace(configuration["RabbitMQ:Uri"]) && string.IsNullOrWhiteSpace(configuration["RabbitMQ:HostName"]))
            {
                return;
            }

            _queue = Channel.CreateBounded<(string, byte[])>(new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true
            });
            _ = Task.Run(SendLoopAsync);
        }

        public Task PublishAsync(string eventName, object payload)
        {
            _queue?.Writer.TryWrite((eventName, Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(new
            {
                EventName = eventName,
                Payload = payload,
                CreatedAt = DateTimeOffset.UtcNow
            }))));

            return Task.CompletedTask;
        }

        private async Task SendLoopAsync()
        {
            await foreach (var (eventName, body) in _queue!.Reader.ReadAllAsync())
            {
                try
                {
                    Send(body);
                }
                catch (Exception ex)
                {
                    CloseConnection();
                    _logger.LogWarning(ex, "RabbitMQ event publish edilemedi: {EventName}", eventName);
                }
            }
        }

        // Yalnızca SendLoopAsync çağırır (tek okuyucu), bu yüzden bağlantı kilitsiz paylaşılabilir.
        private void Send(byte[] body)
        {
            var channel = EnsureChannel();
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";
            channel.BasicPublish(ExchangeName, routingKey: string.Empty, basicProperties: properties, body: body);
        }

        private void CloseConnection()
        {
            try
            {
                _connection?.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "RabbitMQ baglantisi kapatilamadi.");
            }

            _connection = null;
            _channel = null;
        }

        private IModel EnsureChannel()
        {
            if (_channel?.IsOpen == true)
            {
                return _channel;
            }

            CloseConnection();
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:HostName"],
                UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest",
                VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/"
            };

            if (int.TryParse(_configuration["RabbitMQ:Port"], out var port))
            {
                factory.Port = port;
            }

            var uri = _configuration["RabbitMQ:Uri"];
            if (!string.IsNullOrWhiteSpace(uri))
            {
                factory.Uri = new Uri(uri);
            }

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.ExchangeDeclare(ExchangeName, ExchangeType.Fanout, durable: true, autoDelete: false);
            return _channel;
        }
    }
}
