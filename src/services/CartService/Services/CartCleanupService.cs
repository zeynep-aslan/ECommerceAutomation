using CartService.Data;
using Microsoft.EntityFrameworkCore;

namespace CartService.Services;

public class CartCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CartCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);
    private readonly TimeSpan _cartExpiration = TimeSpan.FromDays(7);

    public CartCleanupService(IServiceProvider serviceProvider, ILogger<CartCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOldCartsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up old carts");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }
    }

    private async Task CleanupOldCartsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CartDbContext>();

        var expirationDate = DateTime.UtcNow - _cartExpiration;
        var oldCarts = await db.Carts
            .Where(c => c.UpdatedAt < expirationDate)
            .ToListAsync();

        if (oldCarts.Any())
        {
            db.Carts.RemoveRange(oldCarts);
            await db.SaveChangesAsync();
            _logger.LogInformation("Cleaned up {Count} old carts", oldCarts.Count);
        }
    }
}
