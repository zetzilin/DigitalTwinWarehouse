using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Configurations;

public sealed class BoxConfiguration : IEntityTypeConfiguration<Box>
{
    public void Configure(EntityTypeBuilder<Box> builder)
    {
        builder.ToTable("boxes", table =>
        {
            table.HasCheckConstraint("ck_boxes_quantity", "quantity >= 0");
        });

        builder.HasKey(box => box.BoxId);

        builder.Property(box => box.BoxId)
            .HasColumnName("box_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(box => box.WarehouseId)
            .HasColumnName("warehouse_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(box => box.CurrentSlotId)
            .HasColumnName("current_slot_id")
            .HasMaxLength(32);

        builder.Property(box => box.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(box => box.Description)
            .HasColumnName("description");
        
        builder.Property(box => box.Category)
            .HasColumnName("category")
            .HasMaxLength(100)
            .HasDefaultValue("Uncategorized")
            .IsRequired();

        builder.Property(box => box.Quantity)
            .HasColumnName("quantity")
            .IsRequired();

        builder.Property(box => box.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(box => box.Version)
            .HasColumnName("version")
            .IsConcurrencyToken();

        builder.Property(box => box.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(box => box.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(box => box.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Slot>()
            .WithMany()
            .HasForeignKey(box => box.CurrentSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(box => box.CurrentSlotId)
            .IsUnique();
    }
}