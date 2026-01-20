using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Services;
using SharedKernel.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IEventBus>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<RabbitMqEventBus>>();
    return new RabbitMqEventBus(builder.Configuration.GetConnectionString("RabbitMQ")!, logger);
});

builder.Services.AddHostedService<NotificationEventConsumer>();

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
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Notification" }));

app.MapGet("/api/notifications", async (NotificationDbContext db) =>
{
    var logs = await db.NotificationLogs
        .OrderByDescending(n => n.CreatedAt)
        .Take(100)
        .ToListAsync();

    return Results.Ok(logs);
});

app.MapGet("/api/notifications/order/{orderId:guid}", async (Guid orderId, NotificationDbContext db) =>
{
    var logs = await db.NotificationLogs
        .Where(n => n.OrderId == orderId)
        .OrderBy(n => n.CreatedAt)
        .ToListAsync();

    return Results.Ok(logs);
});

app.Run();
