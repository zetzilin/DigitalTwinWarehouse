using DigitalTwinWarehouse.Api.Contracts.Common;
using DigitalTwinWarehouse.Api.Contracts.Warehouses;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using DigitalTwinWarehouse.Api.Services.Operations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DigitalTwinWarehouse.Api.Domain.Operations;
using DigitalTwinWarehouse.Api.Domain.Warehouses;

namespace DigitalTwinWarehouse.Api.Controllers;

[ApiController]
[Route("warehouses/{warehouseId}/snapshot")]
public sealed class WarehouseSnapshotsController : ControllerBase
{
    private const string WarehouseId = "WH-001";

    private readonly WarehouseDbContext _db;

    public WarehouseSnapshotsController(WarehouseDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType<WarehouseSnapshotResponse>(
        StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WarehouseSnapshotResponse>> GetSnapshot(
        string warehouseId,
        CancellationToken cancellationToken)
    {
        var warehouse =
            string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase)
                ? await _db.Warehouses
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        item => item.WarehouseId == WarehouseId,
                        cancellationToken)
                : null;

        if (warehouse is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "WAREHOUSE_NOT_FOUND",
                Status = StatusCodes.Status404NotFound,
                Title = "Warehouse not found.",
                Detail = $"Warehouse '{warehouseId}' was not found."
            });
        }

        var storedBoxes = await _db.Boxes
            .AsNoTracking()
            .Where(box => box.WarehouseId == WarehouseId)
            .OrderBy(box => box.BoxId)
            .ToListAsync(cancellationToken);

        var boxes = storedBoxes
            .Select(box => new WarehouseBoxResponse(
            box.BoxId,
            box.CurrentSlotId,
            box.DisplayName,
            box.Category,
            box.Status.ToString(),
            box.Quantity,
            box.CreatedAt))
            .ToArray();
        
        var warehouseSlots = await (
            from slot in _db.Slots.AsNoTracking()
            join rack in _db.Racks.AsNoTracking()
                on slot.RackId equals rack.RackId
            join warehouseGroup in _db.WarehouseGroups.AsNoTracking()
                on rack.GroupId equals warehouseGroup.GroupId
            where warehouseGroup.WarehouseId == WarehouseId
            select new { slot.SlotId, slot.Status }
        ).ToListAsync(cancellationToken);

        var occupiedSlotIds = storedBoxes
            .Where(box => box.CurrentSlotId is not null)
            .Select(box => box.CurrentSlotId!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var occupiedSlots = warehouseSlots.Count(
            slot => occupiedSlotIds.Contains(slot.SlotId));

        var blockedEmptySlots = warehouseSlots.Count(
            slot => slot.Status == SlotStatus.Blocked &&
                    !occupiedSlotIds.Contains(slot.SlotId));

        var slotSummary = new WarehouseSlotSummaryResponse(
            warehouseSlots.Count,
            occupiedSlots,
            warehouseSlots.Count - occupiedSlots - blockedEmptySlots,
            blockedEmptySlots);

        var pendingEntities = await _db.OperationRequests
            .AsNoTracking()
            .Where(item => item.WarehouseId == WarehouseId &&
                        item.Status == OperationRequestStatus.PendingApproval)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);

        var pendingOperations = pendingEntities
            .Select(OperationRequestMapper.ToResponse)
            .ToArray();

        return Ok(new WarehouseSnapshotResponse(
            warehouse.WarehouseId,
            warehouse.StateVersion,
            DateTimeOffset.UtcNow,
            boxes,
            pendingOperations,
            slotSummary));
    }
}
