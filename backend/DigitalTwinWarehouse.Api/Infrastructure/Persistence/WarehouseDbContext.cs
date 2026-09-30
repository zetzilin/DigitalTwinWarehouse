using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using DigitalTwinWarehouse.Api.Domain.Operations;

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

    public DbSet<OperationRequest> OperationRequests =>
        Set<OperationRequest>();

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