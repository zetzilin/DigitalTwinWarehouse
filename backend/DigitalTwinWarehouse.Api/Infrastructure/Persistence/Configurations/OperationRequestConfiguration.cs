using DigitalTwinWarehouse.Api.Domain.Operations;
using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Configurations;

public sealed class OperationRequestConfiguration
    : IEntityTypeConfiguration<OperationRequest>
{
    public void Configure(EntityTypeBuilder<OperationRequest> builder)
    {
        builder.ToTable("operation_requests", table =>
        {
            table.HasCheckConstraint(
                "ck_operation_requests_quantity",
                "(operation_type = 'Inbound' AND quantity IS NOT NULL AND quantity > 0) OR " +
                "(operation_type IN ('Move', 'Outbound') AND quantity IS NULL)");
        });

        builder.HasKey(request => request.RequestId);

        builder.Property(request => request.RequestId)
            .HasColumnName("request_id").HasMaxLength(64).IsRequired();
        builder.Property(request => request.WarehouseId)
            .HasColumnName("warehouse_id").HasMaxLength(32).IsRequired();
        builder.Property(request => request.OperationType)
            .HasColumnName("operation_type")
            .HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(request => request.BoxId)
            .HasColumnName("box_id").HasMaxLength(32).IsRequired();
        builder.Property(request => request.FromSlotId)
            .HasColumnName("from_slot_id").HasMaxLength(32);
        builder.Property(request => request.ToSlotId)
            .HasColumnName("to_slot_id").HasMaxLength(32);
        builder.Property(request => request.Quantity)
            .HasColumnName("quantity");
        builder.Property(request => request.Category)
            .HasColumnName("category").HasMaxLength(100);
        builder.Property(request => request.DisplayName)
            .HasColumnName("display_name").HasMaxLength(200);
        builder.Property(request => request.Description)
            .HasColumnName("description");
        builder.Property(request => request.Reason)
            .HasColumnName("reason");
        builder.Property(request => request.RequestedBy)
            .HasColumnName("requested_by").HasMaxLength(32).IsRequired();
        builder.Property(request => request.ReviewedBy)
            .HasColumnName("reviewed_by").HasMaxLength(32);
        builder.Property(request => request.Status)
            .HasColumnName("status")
            .HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(request => request.RejectionReason)
            .HasColumnName("rejection_reason");
        builder.Property(request => request.FailureReason)
            .HasColumnName("failure_reason");
        builder.Property(request => request.IdempotencyKey)
            .HasColumnName("idempotency_key").HasColumnType("uuid");
        builder.Property(request => request.ExpectedWarehouseVersion)
            .HasColumnName("expected_warehouse_version");
        builder.Property(request => request.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(request => request.ReviewedAt)
            .HasColumnName("reviewed_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(request => request.AppliedAt)
            .HasColumnName("applied_at")
            .HasColumnType("timestamp with time zone");

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(request => request.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Slot>()
            .WithMany()
            .HasForeignKey(request => request.FromSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Slot>()
            .WithMany()
            .HasForeignKey(request => request.ToSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(request => new
        {
            request.RequestedBy,
            request.IdempotencyKey
        }).IsUnique();

        builder.HasIndex(request => new
        {
            request.WarehouseId,
            request.BoxId
        })
        .IsUnique()
        .HasFilter("status IN ('PendingApproval', 'Approved', 'Applying')");
    }
}