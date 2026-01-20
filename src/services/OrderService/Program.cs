using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using OrderService.Services;
using SharedContracts.Events;
using SharedKernel.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IEventBus>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<RabbitMqEventBus>>();
    return new RabbitMqEventBus(builder.Configuration.GetConnectionString("RabbitMQ")!, logger);
});

builder.Services.AddHostedService<OrderEventConsumer>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Order" }));

app.MapGet("/api/orders/user/{userId:guid}", async (Guid userId, OrderDbContext db) =>
{
    var orders = await db.Orders
        .Include(o => o.Items)
        .Where(o => o.UserId == userId)
        .OrderByDescending(o => o.CreatedAt)
        .ToListAsync();

    var response = orders.Select(o => new OrderResponse
    {
        Id = o.Id,
        UserId = o.UserId,
        Status = o.Status,
        TotalAmount = o.TotalAmount,
        Items = o.Items.Select(i => new OrderItemResponse
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            Subtotal = i.UnitPrice * i.Quantity
        }).ToList(),
        CreatedAt = o.CreatedAt
    }).ToList();

    return Results.Ok(response);
});

app.MapGet("/api/orders/{id:guid}", async (Guid id, OrderDbContext db) =>
{
    var order = await db.Orders
        .Include(o => o.Items)
        .FirstOrDefaultAsync(o => o.Id == id);

    if (order == null) return Results.NotFound();

    var response = new OrderResponse
    {
        Id = order.Id,
        UserId = order.UserId,
        Status = order.Status,
        TotalAmount = order.TotalAmount,
        Items = order.Items.Select(i => new OrderItemResponse
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            Subtotal = i.UnitPrice * i.Quantity
        }).ToList(),
        CreatedAt = order.CreatedAt
    };

    return Results.Ok(response);
});

app.MapPost("/api/orders", async ([FromBody] CreateOrderRequest request, OrderDbContext db, IEventBus eventBus) =>
{
    var order = new Order
    {
        Id = Guid.NewGuid(),
        UserId = request.UserId,
        Status = "Pending",
        TotalAmount = request.Items.Sum(i => i.UnitPrice * i.Quantity),
        Items = request.Items.Select(i => new OrderItem
        {
            Id = Guid.NewGuid(),
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity
        }).ToList(),
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    db.Orders.Add(order);
    await db.SaveChangesAsync();

    var orderCreatedEvent = new OrderCreatedEvent
    {
        OrderId = order.Id,
        UserId = order.UserId,
        TotalAmount = order.TotalAmount,
        Items = order.Items.Select(i => new SharedContracts.Events.OrderItemDto
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList(),
        CreatedAt = order.CreatedAt
    };

    eventBus.Publish(orderCreatedEvent, "ecommerce", "order.created");

    return Results.Created($"/api/orders/{order.Id}", new { orderId = order.Id, status = order.Status });
});

app.Run();
