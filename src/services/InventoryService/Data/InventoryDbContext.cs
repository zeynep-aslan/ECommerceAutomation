using Microsoft.EntityFrameworkCore;

namespace InventoryService.Data;

public class InventoryItem
{
	public Guid Id { get; set; }
	public Guid ProductId { get; set; }
	public string ProductName { get; set; } = string.Empty;
	public int AvailableQuantity { get; set; }
	public int ReservedQuantity { get; set; }
	public DateTime UpdatedAt { get; set; }
}

public class InventoryReservation
{
	public Guid Id { get; set; }
	public Guid OrderId { get; set; }
	public Guid ProductId { get; set; }
	public int Quantity { get; set; }
	public string Status { get; set; } = "Reserved";
	public DateTime CreatedAt { get; set; }
}

public class InventoryDbContext : DbContext
{
	public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

	public DbSet<InventoryItem> InventoryItems { get; set; }
	public DbSet<InventoryReservation> Reservations { get; set; }

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<InventoryItem>(entity =>
		{
			entity.HasKey(e => e.Id);
			entity.HasIndex(e => e.ProductId).IsUnique();
			entity.Property(e => e.ProductName).IsRequired().HasMaxLength(256);
		});

		modelBuilder.Entity<InventoryReservation>(entity =>
		{
			entity.HasKey(e => e.Id);
			entity.HasIndex(e => e.OrderId);
			entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
		});

		// IMPORTANT:
		// HasData must use deterministic values. Avoid Guid.NewGuid()/DateTime.UtcNow here,
		// otherwise EF treats the model as changed on every run (PendingModelChangesWarning).
		var seedTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

		var productIds = new[]
		{
			Guid.Parse("11111111-1111-1111-1111-111111111111"),
			Guid.Parse("22222222-2222-2222-2222-222222222222"),
			Guid.Parse("33333333-3333-3333-3333-333333333333")
		};

		modelBuilder.Entity<InventoryItem>().HasData(
			new InventoryItem
			{
				Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
				ProductId = productIds[0],
				ProductName = "Laptop",
				AvailableQuantity = 50,
				ReservedQuantity = 0,
				UpdatedAt = seedTime
			},
			new InventoryItem
			{
				Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
				ProductId = productIds[1],
				ProductName = "Smartphone",
				AvailableQuantity = 100,
				ReservedQuantity = 0,
				UpdatedAt = seedTime
			},
			new InventoryItem
			{
				Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
				ProductId = productIds[2],
				ProductName = "Headphones",
				AvailableQuantity = 75,
				ReservedQuantity = 0,
				UpdatedAt = seedTime
			}
		);
	}
}
