using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using SharedContracts.Events;
using SharedKernel.Messaging;

namespace PaymentService.Services;

public class PaymentEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IEventBus _eventBus;
    private readonly ILogger<PaymentEventConsumer> _logger;

    public PaymentEventConsumer(IServiceProvider serviceProvider, IEventBus eventBus, ILogger<PaymentEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _eventBus.Subscribe<InventoryReservedEvent>("payment-inventory-reserved", "ecommerce", "inventory.reserved", async (@event) =>
        {
            await HandleInventoryReservedAsync(@event);
        });

        return Task.CompletedTask;
    }

    private async Task HandleInventoryReservedAsync(InventoryReservedEvent @event)
    {
        if (!@event.Success) return;

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();

        try
        {
            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = @event.OrderId,
                UserId = Guid.Empty,
                Amount = 0,
                Status = "Processing",
                PaymentMethod = "CreditCard",
                TransactionId = Guid.NewGuid().ToString(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            db.Payments.Add(payment);
            await db.SaveChangesAsync();

            await Task.Delay(2000);

            var random = new Random();
            var isSuccess = random.Next(100) < 90;

            if (isSuccess)
            {
                payment.Status = "Completed";
                payment.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                _eventBus.Publish(new PaymentSucceededEvent
                {
                    OrderId = @event.OrderId,
                    PaymentId = payment.Id,
                    Amount = payment.Amount,
                    Timestamp = DateTime.UtcNow
                }, "ecommerce", "payment.succeeded");

                _logger.LogInformation("Payment succeeded for order {OrderId}", @event.OrderId);
            }
            else
            {
                payment.Status = "Failed";
                payment.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                _eventBus.Publish(new PaymentFailedEvent
                {
                    OrderId = @event.OrderId,
                    Reason = "Payment declined by provider",
                    Timestamp = DateTime.UtcNow
                }, "ecommerce", "payment.failed");

                _logger.LogWarning("Payment failed for order {OrderId}", @event.OrderId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment for order {OrderId}", @event.OrderId);

            _eventBus.Publish(new PaymentFailedEvent
            {
                OrderId = @event.OrderId,
                Reason = "Payment processing error",
                Timestamp = DateTime.UtcNow
            }, "ecommerce", "payment.failed");
        }
    }
}
