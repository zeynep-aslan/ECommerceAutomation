using OrderService.Data;
using SharedContracts.Events;
using SharedKernel.Messaging;

namespace OrderService.Services;

public class OrderEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IEventBus _eventBus;
    private readonly ILogger<OrderEventConsumer> _logger;

    public OrderEventConsumer(IServiceProvider serviceProvider, IEventBus eventBus, ILogger<OrderEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _eventBus.Subscribe<InventoryReservedEvent>("order-inventory-reserved", "ecommerce", "inventory.reserved", async (@event) =>
        {
            await HandleInventoryReservedAsync(@event);
        });

        _eventBus.Subscribe<InventoryFailedEvent>("order-inventory-failed", "ecommerce", "inventory.failed", async (@event) =>
        {
            await HandleInventoryFailedAsync(@event);
        });

        _eventBus.Subscribe<PaymentSucceededEvent>("order-payment-succeeded", "ecommerce", "payment.succeeded", async (@event) =>
        {
            await HandlePaymentSucceededAsync(@event);
        });

        _eventBus.Subscribe<PaymentFailedEvent>("order-payment-failed", "ecommerce", "payment.failed", async (@event) =>
        {
            await HandlePaymentFailedAsync(@event);
        });

        return Task.CompletedTask;
    }

    private async Task HandleInventoryReservedAsync(InventoryReservedEvent @event)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await db.Orders.FindAsync(@event.OrderId);
        if (order != null && @event.Success)
        {
            order.Status = "InventoryReserved";
            order.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            _logger.LogInformation("Order {OrderId} inventory reserved", @event.OrderId);
        }
    }

    private async Task HandleInventoryFailedAsync(InventoryFailedEvent @event)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await db.Orders.FindAsync(@event.OrderId);
        if (order != null)
        {
            order.Status = "Cancelled";
            order.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            _logger.LogWarning("Order {OrderId} cancelled: {Reason}", @event.OrderId, @event.Reason);
        }
    }

    private async Task HandlePaymentSucceededAsync(PaymentSucceededEvent @event)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await db.Orders.FindAsync(@event.OrderId);
        if (order != null)
        {
            order.Status = "Paid";
            order.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            _logger.LogInformation("Order {OrderId} paid successfully", @event.OrderId);
        }
    }

    private async Task HandlePaymentFailedAsync(PaymentFailedEvent @event)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await db.Orders.FindAsync(@event.OrderId);
        if (order != null)
        {
            order.Status = "PaymentFailed";
            order.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            _logger.LogWarning("Order {OrderId} payment failed: {Reason}", @event.OrderId, @event.Reason);
        }
    }
}
