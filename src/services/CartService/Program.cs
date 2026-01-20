using CartService.Data;
using CartService.Models;
using CartService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<CartDbContext>(options =>
	options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHostedService<CartCleanupService>();

builder.Services.AddCors(options =>
{
	options.AddDefaultPolicy(policy =>
	{
		policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
	});
});

var app = builder.Build();

// DB migrate (dev için OK). İstersen bunu kaldırıp migration'ları sadece script ile yönetebilirsin.
using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<CartDbContext>();
	db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Cart" }));

app.MapGet("/api/cart/{userId:guid}", async (Guid userId, CartDbContext db) =>
{
	var cart = await db.Carts
		.AsNoTracking()
		.Include(c => c.Items)
		.FirstOrDefaultAsync(c => c.UserId == userId);

	if (cart == null)
		return Results.Ok(new CartResponse { UserId = userId });

	var response = new CartResponse
	{
		Id = cart.Id,
		UserId = cart.UserId,
		Items = cart.Items.Select(i => new CartItemResponse
		{
			Id = i.Id,
			ProductId = i.ProductId,
			ProductName = i.ProductName,
			UnitPrice = i.UnitPrice,
			Quantity = i.Quantity,
			Subtotal = i.UnitPrice * i.Quantity
		}).ToList(),
		TotalAmount = cart.Items.Sum(i => i.UnitPrice * i.Quantity)
	};

	return Results.Ok(response);
});

app.MapPost("/api/cart/{userId:guid}/items", async (
	Guid userId,
	[FromBody] AddToCartRequest request,
	CartDbContext db) =>
{
	// Basit retry: concurrency / transient durumlarda 1-2 kez tekrar dene
	const int maxRetries = 2;

	for (var attempt = 1; attempt <= maxRetries; attempt++)
	{
		try
		{
			// Cart'ı DB'den çek (tracked)
			var cart = await db.Carts
				.Include(c => c.Items)
				.FirstOrDefaultAsync(c => c.UserId == userId);

			if (cart == null)
			{
				cart = new Cart
				{
					Id = Guid.NewGuid(),
					UserId = userId,
					CreatedAt = DateTime.UtcNow,
					UpdatedAt = DateTime.UtcNow
				};
				db.Carts.Add(cart);
				// CartItems burada boş olabilir, ama navigation üzerinden eklemek yerine DB set üzerinden ilerleyeceğiz
			}

			// Item'ı DB set üzerinden bul (daha deterministik)
			var existingItem = await db.CartItems
				.FirstOrDefaultAsync(i => i.CartId == cart.Id && i.ProductId == request.ProductId);

			if (existingItem != null)
			{
				existingItem.Quantity += request.Quantity;
			}
			else
			{
				db.CartItems.Add(new CartItem
				{
					Id = Guid.NewGuid(),
					CartId = cart.Id,
					ProductId = request.ProductId,
					ProductName = request.ProductName,
					UnitPrice = request.UnitPrice,
					Quantity = request.Quantity
				});
			}

			cart.UpdatedAt = DateTime.UtcNow;

			await db.SaveChangesAsync();
			return Results.Ok(new { message = "Item added to cart" });
		}
		catch (DbUpdateConcurrencyException) when (attempt < maxRetries)
		{
			// ChangeTracker state temizle, tekrar dene
			db.ChangeTracker.Clear();
		}
	}

	return Results.Problem("A concurrency error occurred while updating the cart. Please retry.");
});

app.MapPut("/api/cart/{userId:guid}/items/{itemId:guid}", async (
	Guid userId,
	Guid itemId,
	[FromBody] UpdateCartItemRequest request,
	CartDbContext db) =>
{
	var cartExists = await db.Carts.AnyAsync(c => c.UserId == userId);
	if (!cartExists) return Results.NotFound();

	var item = await db.CartItems.FirstOrDefaultAsync(i => i.Id == itemId);
	if (item == null) return Results.NotFound();

	item.Quantity = request.Quantity;
	await db.SaveChangesAsync();

	return Results.Ok(new { message = "Cart item updated" });
});

app.MapDelete("/api/cart/{userId:guid}", async (Guid userId, CartDbContext db) =>
{
	var cart = await db.Carts
		.Include(c => c.Items)
		.FirstOrDefaultAsync(c => c.UserId == userId);

	if (cart == null) return Results.NotFound();

	db.Carts.Remove(cart);
	await db.SaveChangesAsync();

	return Results.NoContent();
});

app.MapDelete("/api/cart/{userId:guid}/items/{itemId:guid}", async (Guid userId, Guid itemId, CartDbContext db) =>
{
	var cart = await db.Carts
		.Include(c => c.Items)
		.FirstOrDefaultAsync(c => c.UserId == userId);

	if (cart == null) return Results.NotFound();

	var item = cart.Items.FirstOrDefault(i => i.Id == itemId);
	if (item == null) return Results.NotFound();

	cart.Items.Remove(item);
	cart.UpdatedAt = DateTime.UtcNow;

	await db.SaveChangesAsync();
	return Results.NoContent();
});

app.Run();
