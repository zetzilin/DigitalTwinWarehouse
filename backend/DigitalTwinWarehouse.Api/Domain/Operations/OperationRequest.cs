namespace DigitalTwinWarehouse.Api.Domain.Operations;

public sealed class OperationRequest
{
    public string RequestId { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;
    public OperationType OperationType { get; set; }
    public string BoxId { get; set; } = string.Empty;
    public string? FromSlotId { get; set; }
    public string? ToSlotId { get; set; }

    // Only inbound requests specify a quantity.
    public int? Quantity { get; set; }

    public string? Category { get; set; }
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string? Reason { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public string? ReviewedBy { get; set; }
    public OperationRequestStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public string? FailureReason { get; set; }
    public Guid IdempotencyKey { get; set; }
    public long ExpectedWarehouseVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset? AppliedAt { get; set; }
}