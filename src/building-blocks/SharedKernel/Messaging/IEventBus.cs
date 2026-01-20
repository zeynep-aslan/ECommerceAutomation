namespace SharedKernel.Messaging;

public interface IEventBus
{
    void Publish<T>(T @event, string exchangeName, string routingKey) where T : class;
    void Subscribe<T>(string queueName, string exchangeName, string routingKey, Func<T, Task> handler) where T : class;
}
