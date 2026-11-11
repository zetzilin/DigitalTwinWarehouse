using DigitalTwinWarehouse.Api.Domain.Operations;

namespace DigitalTwinWarehouse.Api.Contracts.Operations;

public sealed record CreateOperationRequestRequest(
    OperationType OperationType,
    string? BoxId,
    string? FromSlotId,
    string? ToSlotId,
    string? DisplayName,
    string? Description,
    string? Reason,
    string IdempotencyKey,
    long ExpectedWarehouseVersion,
    string? Category = null,
    int? Quantity = null
);