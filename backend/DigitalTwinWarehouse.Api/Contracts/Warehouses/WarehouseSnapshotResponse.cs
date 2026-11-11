using DigitalTwinWarehouse.Api.Contracts.Operations;

namespace DigitalTwinWarehouse.Api.Contracts.Warehouses;

public sealed record WarehouseSnapshotResponse(
    string WarehouseId,
    long StateVersion,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<WarehouseBoxResponse> Boxes,
    IReadOnlyList<OperationRequestResponse> PendingOperations,
    WarehouseSlotSummaryResponse SlotSummary
);

public sealed record WarehouseBoxResponse(
    string BoxId,
    string? CurrentSlotId,
    string DisplayName,
    string Category,
    string Status,
    int Quantity,
    DateTimeOffset CreatedAt
);

public sealed record WarehouseSlotSummaryResponse(
    int TotalSlots,
    int OccupiedSlots,
    int AvailableSlots,
    int BlockedEmptySlots
);

public sealed record WarehouseSlotResponse(
    string SlotId,
    string GroupId,
    string RackId,
    int LevelNumber,
    int PositionNumber,
    bool IsOccupied
);
