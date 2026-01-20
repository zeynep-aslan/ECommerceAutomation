using InventoryService.Data;
using Microsoft.EntityFrameworkCore;
using SharedContracts.Events;
using SharedKernel.Messaging;

namespace InventoryService.Services;

public class InventoryEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IEventBus _eventBus;
    private readonly ILogger<InventoryEventConsumer> _logger;

    public InventoryEventConsumer(IServiceProvider serviceProvider, IEventBus eventBus, ILogger<InventoryEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _eventBus.Subscribe<OrderCreatedEvent>("inventory-order-created", "ecommerce", "order.created", async (@event) =>
        {
            await HandleOrderCreatedAsync(@event);
        });

        return Task.CompletedTask;
    }

    private async Task HandleOrderCreatedAsync(OrderCreatedEvent @event)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

        try
        {
            foreach (var item in @event.Items)
            {
                var inventoryItem = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == item.ProductId);
                
                if (inventoryItem == null || inventoryItem.AvailableQuantity < item.Quantity)
                {
                    _logger.LogWarning("Insufficient inventory for product {ProductId} in order {OrderId}", item.ProductId, @event.OrderId);
                    
                    _eventBus.Publish(new InventoryFailedEvent
                    {
                        OrderId = @event.OrderId,
                        Reason = $"Insufficient stock for {item.ProductName}",
                        Timestamp = DateTime.UtcNow
                    }, "ecommerce", "inventory.failed");
                    
                    return;
                }
            }

            foreach (var item in @event.Items)
            {
                var inventoryItem = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == item.ProductId);
                if (inventoryItem != null)
                {
                    inventoryItem.AvailableQuantity -= item.Quantity;
                    inventoryItem.ReservedQuantity += item.Quantity;
                    inventoryItem.UpdatedAt = DateTime.UtcNow;

                    db.Reservations.Add(new InventoryReservation
                    {
                        Id = Guid.NewGuid(),
                        OrderId = @event.OrderId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Status = "Reserved",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await db.SaveChangesAsync();

            _eventBus.Publish(new InventoryReservedEvent
            {
                OrderId = @event.OrderId,
                Success = true,
                Message = "Inventory reserved successfully",
                Timestamp = DateTime.UtcNow
            }, "ecommerce", "inventory.reserved");

            _logger.LogInformation("Inventory reserved for order {OrderId}", @event.OrderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reserving inventory for order {OrderId}", @event.OrderId);
            
            _eventBus.Publish(new InventoryFailedEvent
            {
                OrderId = @event.OrderId,
                Reason = "Error processing inventory reservation",
                Timestamp = DateTime.UtcNow
            }, "ecommerce", "inventory.failed");
        }
    }
}
