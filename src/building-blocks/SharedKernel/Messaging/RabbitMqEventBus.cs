using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace SharedKernel.Messaging;

public class RabbitMqEventBus : IEventBus, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMqEventBus> _logger;

    public RabbitMqEventBus(string connectionString, ILogger<RabbitMqEventBus> logger)
    {
        _logger = logger;
        var factory = new ConnectionFactory { Uri = new Uri(connectionString) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
    }

    public void Publish<T>(T @event, string exchangeName, string routingKey) where T : class
    {
        _channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Topic, durable: true);

        var json = JsonSerializer.Serialize(@event);
        var body = Encoding.UTF8.GetBytes(json);

        _channel.BasicPublish(
            exchange: exchangeName,
            routingKey: routingKey,
            basicProperties: null,
            body: body);

        _logger.LogInformation("Published event {EventType} to {Exchange}/{RoutingKey}", typeof(T).Name, exchangeName, routingKey);
    }

    public void Subscribe<T>(string queueName, string exchangeName, string routingKey, Func<T, Task> handler) where T : class
    {
        _channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queue: queueName, exchange: exchangeName, routingKey: routingKey);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var @event = JsonSerializer.Deserialize<T>(json);

                if (@event != null)
                {
                    await handler(@event);
                    _channel.BasicAck(ea.DeliveryTag, false);
                    _logger.LogInformation("Processed event {EventType} from {Queue}", typeof(T).Name, queueName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event {EventType} from {Queue}", typeof(T).Name, queueName);
                _channel.BasicNack(ea.DeliveryTag, false, true);
            }
        };

        _channel.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);
        _logger.LogInformation("Subscribed to {Queue} on {Exchange}/{RoutingKey}", queueName, exchangeName, routingKey);
    }

    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }
}
