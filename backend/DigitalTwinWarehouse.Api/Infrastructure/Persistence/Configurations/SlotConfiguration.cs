using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Configurations;

public sealed class SlotConfiguration : IEntityTypeConfiguration<Slot>
{
    public void Configure(EntityTypeBuilder<Slot> builder)
    {
        builder.ToTable("slots", table =>
        {
            table.HasCheckConstraint(
                "ck_slots_level_number",
                "level_number BETWEEN 1 AND 5");

            table.HasCheckConstraint(
                "ck_slots_position_number",
                "position_number BETWEEN 1 AND 3");
        });

        builder.HasKey(slot => slot.SlotId);

        builder.Property(slot => slot.SlotId)
            .HasColumnName("slot_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(slot => slot.RackId)
            .HasColumnName("rack_id")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(slot => slot.LevelNumber)
            .HasColumnName("level_number");

        builder.Property(slot => slot.PositionNumber)
            .HasColumnName("position_number");

        builder.Property(slot => slot.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.HasOne<Rack>()
            .WithMany()
            .HasForeignKey(slot => slot.RackId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(slot => new
            {
                slot.RackId,
                slot.LevelNumber,
                slot.PositionNumber
            })
            .IsUnique();
    }
}