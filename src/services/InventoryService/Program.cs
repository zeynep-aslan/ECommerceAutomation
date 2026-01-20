using InventoryService.Data;
using InventoryService.Services;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IEventBus>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<RabbitMqEventBus>>();
    return new RabbitMqEventBus(builder.Configuration.GetConnectionString("RabbitMQ")!, logger);
});

builder.Services.AddHostedService<InventoryEventConsumer>();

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
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Inventory" }));

app.MapGet("/api/inventory", async (InventoryDbContext db) =>
{
    return Results.Ok(await db.InventoryItems.ToListAsync());
});

app.MapGet("/api/inventory/{productId:guid}", async (Guid productId, InventoryDbContext db) =>
{
    var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
    return item is not null ? Results.Ok(item) : Results.NotFound();
});

app.Run();
