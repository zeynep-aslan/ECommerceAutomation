using IdentityService.Data;
using IdentityService.Models;
using IdentityService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<AuthService>();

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
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Identity" }));

app.MapPost("/api/auth/register", async ([FromBody] RegisterRequest request, AuthService authService) =>
{
    var user = await authService.RegisterAsync(request.Email, request.Password, request.FullName);
    if (user == null)
        return Results.BadRequest(new { message = "User already exists" });

    var token = authService.GenerateToken(user);
    return Results.Ok(new AuthResponse
    {
        Token = token,
        UserId = user.Id,
        Email = user.Email,
        FullName = user.FullName
    });
});

app.MapPost("/api/auth/login", async ([FromBody] LoginRequest request, AuthService authService) =>
{
    var user = await authService.LoginAsync(request.Email, request.Password);
    if (user == null)
        return Results.Unauthorized();

    var token = authService.GenerateToken(user);
    return Results.Ok(new AuthResponse
    {
        Token = token,
        UserId = user.Id,
        Email = user.Email,
        FullName = user.FullName
    });
});

app.Run();
