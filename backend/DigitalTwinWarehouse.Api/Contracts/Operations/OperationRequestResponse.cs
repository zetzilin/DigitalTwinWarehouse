using DigitalTwinWarehouse.Api.Domain.Operations;

namespace DigitalTwinWarehouse.Api.Contracts.Operations;

public sealed record OperationRequestResponse(
    string RequestId,
    string WarehouseId,
    OperationType OperationType,
    string BoxId,
    string? FromSlotId,
    string? ToSlotId,
    string? DisplayName,
    string? Description,
    string? Reason,
    string RequestedBy,
    string? ReviewedBy,
    OperationRequestStatus Status,
    string? RejectionReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset? AppliedAt,
    long ExpectedWarehouseVersion,
    int? Quantity = null,
    string? FailureReason = null,
    string? Category = null
);