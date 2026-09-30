using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence;

public sealed class WarehouseDbContext : DbContext
{
    public WarehouseDbContext(
        DbContextOptions<WarehouseDbContext> options
    ) : base(options)
    {
    }

    public DbSet<Warehouse> Warehouses =>
        Set<Warehouse>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(WarehouseDbContext).Assembly
        );
    }
}