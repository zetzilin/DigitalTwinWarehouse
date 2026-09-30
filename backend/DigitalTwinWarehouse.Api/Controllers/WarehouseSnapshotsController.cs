using DigitalTwinWarehouse.Api.Contracts.Common;
using DigitalTwinWarehouse.Api.Contracts.Warehouses;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using DigitalTwinWarehouse.Api.Services.Operations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DigitalTwinWarehouse.Api.Domain.Operations;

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
                box.Status.ToString(),
                box.Quantity))
            .ToArray();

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
            pendingOperations));
    }
}