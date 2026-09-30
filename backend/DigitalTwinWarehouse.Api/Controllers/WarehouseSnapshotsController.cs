using DigitalTwinWarehouse.Api.Contracts.Common;
using DigitalTwinWarehouse.Api.Contracts.Warehouses;
using Microsoft.AspNetCore.Mvc;
using DigitalTwinWarehouse.Api.Contracts.Operations;
using DigitalTwinWarehouse.Api.Services.Operations;

namespace DigitalTwinWarehouse.Api.Controllers;

[ApiController]
[Route("warehouses/{warehouseId}/snapshot")]
public sealed class WarehouseSnapshotsController : ControllerBase
{
    private const string WarehouseId = "WH-001";

    private readonly InMemoryOperationRequestStore _requestStore;

    public WarehouseSnapshotsController(
        InMemoryOperationRequestStore requestStore
    )
    {
        _requestStore = requestStore;
    }

    [HttpGet]
    [ProducesResponseType<WarehouseSnapshotResponse>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    public ActionResult<WarehouseSnapshotResponse> GetSnapshot(
        string warehouseId
    )
    {
        if (!string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            return NotFound(
                new ApiErrorResponse
                {
                    Code = "WAREHOUSE_NOT_FOUND",
                    Status = StatusCodes.Status404NotFound,
                    Title = "Warehouse not found.",
                    Detail =
                        $"Warehouse '{warehouseId}' was not found."
                }
            );
        }

        WarehouseBoxResponse[] boxes =
        [
            new(
                "BOX-000002",
                "G3-R05-L03-P02",
                "Test Box 2",
                "Stored"
            )
        ];

        var pendingOperations =
            _requestStore.GetPendingForWarehouse(WarehouseId);

        return Ok(
            new WarehouseSnapshotResponse(
                WarehouseId,
                1,
                DateTimeOffset.UtcNow,
                boxes,
                pendingOperations
            )
        );
    }
}