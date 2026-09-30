using System.Text.Json.Serialization;
using DigitalTwinWarehouse.Api.Services.Operations;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
