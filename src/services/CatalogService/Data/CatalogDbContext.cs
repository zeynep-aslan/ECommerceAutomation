using Microsoft.EntityFrameworkCore;

namespace CatalogService.Data;

public class Product
{
	public Guid Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;
	public decimal Price { get; set; }
	public string Category { get; set; } = string.Empty;
	public string ImageUrl { get; set; } = string.Empty;
	public int StockQuantity { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime UpdatedAt { get; set; }
}

public class CatalogDbContext : DbContext
{
	public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

	public DbSet<Product> Products { get; set; }

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<Product>(entity =>
		{
			entity.HasKey(e => e.Id);
			entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
			entity.Property(e => e.Description).HasMaxLength(2000);
			entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
			entity.Property(e => e.Category).HasMaxLength(100);
			entity.Property(e => e.ImageUrl).HasMaxLength(500);
		});

		// IMPORTANT:
		// For HasData, values must be deterministic. Avoid Guid.NewGuid() / DateTime.UtcNow here,
		// otherwise EF thinks the model changes on every run (PendingModelChangesWarning).
		var seedTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

		modelBuilder.Entity<Product>().HasData(
			new Product
			{
				Id = new Guid("11111111-1111-1111-1111-111111111111"),
				Name = "Laptop",
				Description = "High performance laptop",
				Price = 999.99m,
				Category = "Electronics",
				ImageUrl = "https://m.media-amazon.com/images/I/4171laohpsL._AC_SR290,290_.jpg",
				StockQuantity = 50,
				CreatedAt = seedTime,
				UpdatedAt = seedTime
			},
			new Product
			{
				Id = new Guid("22222222-2222-2222-2222-222222222222"),
				Name = "Smartphone",
				Description = "Latest model smartphone",
				Price = 699.99m,
				Category = "Electronics",
				ImageUrl = "https://cdn.cimri.io/image/1200x1200/apple-iphone-16-pro-max-256gb-col-titanyum_917055484.jpg",
				StockQuantity = 100,
				CreatedAt = seedTime,
				UpdatedAt = seedTime
			},
			new Product
			{
				Id = new Guid("33333333-3333-3333-3333-333333333333"),
				Name = "Headphones",
				Description = "Wireless noise-canceling headphones",
				Price = 199.99m,
				Category = "Electronics",
				ImageUrl = "https://www.sony.com.tr/image/5d02da5df552836db894cead8a68f5f3?fmt=pjpeg&resMode=bisharp&wid=360",
				StockQuantity = 75,
				CreatedAt = seedTime,
				UpdatedAt = seedTime
			}
		);
	}
}
