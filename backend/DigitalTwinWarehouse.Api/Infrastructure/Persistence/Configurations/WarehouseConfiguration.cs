using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Configurations;

public sealed class WarehouseConfiguration :
    IEntityTypeConfiguration<Warehouse>
{
    public void Configure(
        EntityTypeBuilder<Warehouse> builder
    )
    {
        builder.ToTable("warehouses");

        builder.HasKey(warehouse =>
            warehouse.WarehouseId
        );

        builder.Property(warehouse =>
                warehouse.WarehouseId
            )
            .HasColumnName("warehouse_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(warehouse =>
                warehouse.Name
            )
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(warehouse =>
                warehouse.TimeZone
            )
            .HasColumnName("timezone")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(warehouse =>
                warehouse.Status
            )
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(warehouse =>
                warehouse.StateVersion
            )
            .HasColumnName("state_version")
            .IsConcurrencyToken();

        builder.Property(warehouse =>
                warehouse.CreatedAt
            )
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(warehouse =>
                warehouse.UpdatedAt
            )
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");
    }
}