using DigitalTwinWarehouse.Api.Contracts.Common;
using DigitalTwinWarehouse.Api.Contracts.Warehouses;
using DigitalTwinWarehouse.Api.Domain.Warehouses;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalTwinWarehouse.Api.Controllers;

[ApiController]
[Route("warehouses/{warehouseId}/slots")]
public sealed class WarehouseSlotsController : ControllerBase
{
    private const string WarehouseId = "WH-001";
    private readonly WarehouseDbContext _db;

    public WarehouseSlotsController(WarehouseDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseSlotResponse>>> GetSlots(
        string warehouseId,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "WAREHOUSE_NOT_FOUND",
                Status = StatusCodes.Status404NotFound,
                Title = "Warehouse not found.",
                Detail = $"Warehouse '{warehouseId}' was not found."
            });
        }

        var slots = await (
            from slot in _db.Slots.AsNoTracking()
            join rack in _db.Racks.AsNoTracking()
                on slot.RackId equals rack.RackId
            join groupItem in _db.WarehouseGroups.AsNoTracking()
                on rack.GroupId equals groupItem.GroupId
            where groupItem.WarehouseId == WarehouseId
                && slot.Status == SlotStatus.Active
            orderby groupItem.DisplayOrder, rack.DisplayOrder,
                slot.LevelNumber, slot.PositionNumber
            select new
            {
                slot.SlotId,
                groupItem.GroupId,
                rack.RackId,
                slot.LevelNumber,
                slot.PositionNumber
            }
        ).ToListAsync(cancellationToken);

        var occupiedIds = (
            await _db.Boxes.AsNoTracking()
                .Where(box => box.WarehouseId == WarehouseId &&
                              box.CurrentSlotId != null)
                .Select(box => box.CurrentSlotId!)
                .ToListAsync(cancellationToken)
        ).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var response = slots
            .Select(slot => new WarehouseSlotResponse(
                slot.SlotId,
                slot.GroupId,
                slot.RackId,
                slot.LevelNumber,
                slot.PositionNumber,
                occupiedIds.Contains(slot.SlotId)))
            .ToArray();

        return Ok(response);
    }
}