using DigitalTwinWarehouse.Api.Domain.Accounts;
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

    public DbSet<WarehouseUser> Users => Set<WarehouseUser>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<WarehouseUser>(user =>
        {
            user.ToTable("users");
            user.HasKey(item => item.UserId);
            user.Property(item => item.UserId).HasColumnName("user_id").HasMaxLength(32);
            user.Property(item => item.PasswordHash).HasColumnName("password_hash").IsRequired();
            user.HasMany(item => item.Roles).WithOne().HasForeignKey(role => role.UserId);
        });
        modelBuilder.Entity<WarehouseUserRole>(role =>
        {
            role.ToTable("user_roles");
            role.HasKey(item => new { item.UserId, item.Role });
            role.Property(item => item.UserId).HasColumnName("user_id").HasMaxLength(32);
            role.Property(item => item.Role).HasColumnName("role").HasMaxLength(32);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(WarehouseDbContext).Assembly
        );
    }
}