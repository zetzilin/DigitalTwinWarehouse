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

    public DbSet<WarehouseGroup> WarehouseGroups =>
        Set<WarehouseGroup>();

    public DbSet<Rack> Racks =>
        Set<Rack>();

    public DbSet<Slot> Slots =>
        Set<Slot>();

    public DbSet<Box> Boxes =>
        Set<Box>();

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