using NotificationService.Data;
using SharedContracts.Events;
using SharedKernel.Messaging;

namespace NotificationService.Services;

public class NotificationEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IEventBus _eventBus;
    private readonly ILogger<NotificationEventConsumer> _logger;

    public NotificationEventConsumer(IServiceProvider serviceProvider, IEventBus eventBus, ILogger<NotificationEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _eventBus.Subscribe<OrderCreatedEvent>("notification-order-created", "ecommerce", "order.created", async (@event) =>
        {
            await LogNotificationAsync("OrderCreated", @event.OrderId, $"Order created with total amount {@event.TotalAmount:C}");
        });

        _eventBus.Subscribe<InventoryReservedEvent>("notification-inventory-reserved", "ecommerce", "inventory.reserved", async (@event) =>
        {
            await LogNotificationAsync("InventoryReserved", @event.OrderId, @event.Message);
        });

        _eventBus.Subscribe<InventoryFailedEvent>("notification-inventory-failed", "ecommerce", "inventory.failed", async (@event) =>
        {
            await LogNotificationAsync("InventoryFailed", @event.OrderId, @event.Reason);
        });

        _eventBus.Subscribe<PaymentSucceededEvent>("notification-payment-succeeded", "ecommerce", "payment.succeeded", async (@event) =>
        {
            await LogNotificationAsync("PaymentSucceeded", @event.OrderId, $"Payment of {@event.Amount:C} completed successfully");
        });

        _eventBus.Subscribe<PaymentFailedEvent>("notification-payment-failed", "ecommerce", "payment.failed", async (@event) =>
        {
            await LogNotificationAsync("PaymentFailed", @event.OrderId, @event.Reason);
        });

        return Task.CompletedTask;
    }

    private async Task LogNotificationAsync(string eventType, Guid orderId, string message)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();

        var notification = new NotificationLog
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            OrderId = orderId,
            Message = message,
            CreatedAt = DateTime.UtcNow
        };

        db.NotificationLogs.Add(notification);
        await db.SaveChangesAsync();

        _logger.LogInformation("[{EventType}] Order {OrderId}: {Message}", eventType, orderId, message);
    }
}
