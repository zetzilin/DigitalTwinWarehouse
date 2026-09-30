using System.Text.Json.Serialization;
using DigitalTwinWarehouse.Api.Services.Operations;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

var warehouseDatabaseConnection =
    builder.Configuration.GetConnectionString(
        "WarehouseDatabase"
    ) ??
    throw new InvalidOperationException(
        "Connection string 'WarehouseDatabase' was not configured."
    );

// Add services to the container.

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        );
    });

builder.Services.AddDbContext<WarehouseDbContext>(
    options =>
        options.UseNpgsql(warehouseDatabaseConnection)
);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<InMemoryOperationRequestStore>();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("SeedLayout"))
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<WarehouseDbContext>();

    await WarehouseLayoutSeeder.SeedAsync(db);

    Console.WriteLine("Warehouse layout seed completed.");
    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
