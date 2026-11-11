using DigitalTwinWarehouse.Api.Domain.Operations;
using DigitalTwinWarehouse.Api.Domain.Warehouses;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DigitalTwinWarehouse.Api.Services.Operations;

public sealed class OperationApplyService
{
    private const string WarehouseId = "WH-001";
    private readonly WarehouseDbContext _db;

    public OperationApplyService(WarehouseDbContext db)
    {
        _db = db;
    }

    public async Task<OperationApplyResult> ApplyAsync(
        string warehouseId,
        string requestId,
        CancellationToken cancellationToken
    )
    {
        if (!string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase))
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "WAREHOUSE_NOT_FOUND",
                "Warehouse not found.",
                $"Warehouse '{warehouseId}' was not found."
            );
        }

        var normalizedRequestId = requestId.Trim().ToUpperInvariant();

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

            var request = await _db.OperationRequests.SingleOrDefaultAsync(
                item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId,
                cancellationToken);

            if (request is null)
            {
                return CreateError(
                    StatusCodes.Status404NotFound,
                    "OPERATION_REQUEST_NOT_FOUND",
                    "Operation request not found.",
                    $"Operation request '{requestId}' was not found."
                );
            }

            if (request.Status != OperationRequestStatus.Approved)
            {
                return CreateError(
                    StatusCodes.Status409Conflict,
                    "REQUEST_NOT_APPROVED",
                    "Operation request is not approved.",
                    $"Current status is {request.Status}."
                );
            }

            async Task<OperationApplyResult> FailApplyAsync(
                string code,
                string title,
                string detail)
            {
                request.Status = OperationRequestStatus.Failed;
                request.FailureReason = detail;

                await _db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return CreateError(
                    StatusCodes.Status409Conflict,
                    code,
                    title,
                    detail
                );
            }

            var inbound = request.OperationType == OperationType.Inbound;
            var outbound = request.OperationType == OperationType.Outbound;
            var move = request.OperationType == OperationType.Move;
            if ((!inbound && !outbound && !move) ||
                (!outbound && request.ToSlotId is null) ||
                (!inbound && request.FromSlotId is null) ||
                (inbound && (request.Quantity is null or <= 0 ||
                             string.IsNullOrWhiteSpace(request.Category) ||
                             string.IsNullOrWhiteSpace(request.DisplayName))))
            {
                return await FailApplyAsync(
                    "OPERATION_NOT_SUPPORTED",
                    "This operation cannot be applied.",
                    "Only complete Inbound, Move and Outbound requests are supported."
                );
            }

            var warehouse = await _db.Warehouses.SingleOrDefaultAsync(
                item => item.WarehouseId == WarehouseId,
                cancellationToken);

            if (warehouse is null)
            {
                return CreateError(
                    StatusCodes.Status404NotFound,
                    "WAREHOUSE_NOT_FOUND",
                    "Warehouse not found.",
                    $"Warehouse '{warehouseId}' was not found."
                );
            }

            var box = await _db.Boxes.SingleOrDefaultAsync(
                item => item.BoxId == request.BoxId &&
                        item.WarehouseId == WarehouseId,
                cancellationToken);

            if (!inbound && box is null)
            {
                return await FailApplyAsync(
                    "BOX_NOT_FOUND",
                    "Box not found.",
                    $"Box '{request.BoxId}' no longer exists."
                );
            }

            if (!inbound && box is not null && (box.Status != BoxStatus.Stored ||
                !string.Equals(
                    box.CurrentSlotId,
                    request.FromSlotId,
                    StringComparison.OrdinalIgnoreCase)))
            {
                return await FailApplyAsync(
                    "SOURCE_SLOT_CHANGED",
                    "Box state has changed.",
                    "The box is no longer stored in the requested source slot."
                );
            }

            if (!outbound)
            {
                var targetSlot = await _db.Slots.AsNoTracking()
                    .SingleOrDefaultAsync(
                        item => item.SlotId == request.ToSlotId && _db.Racks.Any(rack => rack.RackId == item.RackId && _db.WarehouseGroups.Any(group => group.GroupId == rack.GroupId && group.WarehouseId == WarehouseId)),
                        cancellationToken);

                if (targetSlot is null)
                {
                    return await FailApplyAsync(
                        "SLOT_NOT_FOUND",
                        "Target slot not found.",
                        $"Slot '{request.ToSlotId}' no longer exists."
                    );
                }

                if (targetSlot.Status != SlotStatus.Active ||
                    await _db.Boxes.AnyAsync(
                        item => item.CurrentSlotId == request.ToSlotId,
                        cancellationToken))
                {
                    return await FailApplyAsync(
                        "TARGET_SLOT_UNAVAILABLE",
                        "Target slot is unavailable.",
                        "The target slot is blocked or occupied."
                    );
                }
            }

            var appliedAt = DateTimeOffset.UtcNow;

            if (inbound)
            {
                if (box is not null)
                {
                    return await FailApplyAsync(
                        "BOX_ALREADY_EXISTS",
                        "Box already exists.",
                        $"Box '{request.BoxId}' already exists.");
                }

                _db.Boxes.Add(new Box
                {
                    BoxId = request.BoxId,
                    WarehouseId = WarehouseId,
                    CurrentSlotId = request.ToSlotId,
                    DisplayName = request.DisplayName!,
                    Category = request.Category!,
                    Quantity = request.Quantity!.Value,
                    Status = BoxStatus.Stored,
                    Version = 1,
                    CreatedAt = appliedAt,
                    UpdatedAt = appliedAt
                });
            }
            else
            {
                box!.CurrentSlotId = outbound ? null : request.ToSlotId;
                if (outbound) box.Status = BoxStatus.Outbound;
                box.Version++;
                box.UpdatedAt = appliedAt;
            }

            warehouse.StateVersion++;
            warehouse.UpdatedAt = appliedAt;

            request.Status = OperationRequestStatus.Applied;
            request.AppliedAt = appliedAt;

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return OperationApplyResult.Success(OperationRequestMapper.ToResponse(request));
        }
        catch (DbUpdateConcurrencyException)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "STATE_CONFLICT",
                "Warehouse state changed concurrently.",
                "Refresh the snapshot before trying again."
            );
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            (pg.SqlState == "40001" || pg.SqlState == "23505"))
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "STATE_CONFLICT",
                "Warehouse state changed concurrently.",
                "Refresh the snapshot before trying again."
            );
        }
        catch (PostgresException ex) when (
            ex.SqlState == "40001" || ex.SqlState == "23505")
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "STATE_CONFLICT",
                "Warehouse state changed concurrently.",
                "Refresh the snapshot before trying again."
            );
        }
    }

    private static OperationApplyResult CreateError(
        int status,
        string code,
        string title,
        string detail
    ) => OperationApplyResult.Failure(status, code, title, detail);
}