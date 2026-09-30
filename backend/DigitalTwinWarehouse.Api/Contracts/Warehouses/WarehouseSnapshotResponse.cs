using DigitalTwinWarehouse.Api.Contracts.Operations;

namespace DigitalTwinWarehouse.Api.Contracts.Warehouses;

public sealed record WarehouseSnapshotResponse(
    string WarehouseId,
    long StateVersion,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<WarehouseBoxResponse> Boxes,
    IReadOnlyList<OperationRequestResponse> PendingOperations
);

public sealed record WarehouseBoxResponse(
    string BoxId,
    string? CurrentSlotId,
    string DisplayName,
    string Status,
    int Quantity
);