using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Configurations;

public sealed class WarehouseGroupConfiguration :
    IEntityTypeConfiguration<WarehouseGroup>
{
    public void Configure(
        EntityTypeBuilder<WarehouseGroup> builder
    )
    {
        builder.ToTable("warehouse_groups");

        builder.HasKey(group =>
            group.GroupId
        );

        builder.Property(group =>
                group.GroupId
            )
            .HasColumnName("group_id")
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(group =>
                group.WarehouseId
            )
            .HasColumnName("warehouse_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(group =>
                group.DisplayOrder
            )
            .HasColumnName("display_order");

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(group =>
                group.WarehouseId
            )
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(group => new
            {
                group.WarehouseId,
                group.DisplayOrder
            })
            .IsUnique();
    }
}