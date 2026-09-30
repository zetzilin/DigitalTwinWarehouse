using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Configurations;

public sealed class RackConfiguration : IEntityTypeConfiguration<Rack>
{
    public void Configure(EntityTypeBuilder<Rack> builder)
    {
        builder.ToTable("racks");

        builder.HasKey(rack => rack.RackId);

        builder.Property(rack => rack.RackId)
            .HasColumnName("rack_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(rack => rack.GroupId)
            .HasColumnName("group_id")
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(rack => rack.DisplayOrder)
            .HasColumnName("display_order");

        builder.HasOne<WarehouseGroup>()
            .WithMany()
            .HasForeignKey(rack => rack.GroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(rack => new
            {
                rack.GroupId,
                rack.DisplayOrder
            })
            .IsUnique();
    }
}