using DigitalTwinWarehouse.Api.Contracts.Common;
using DigitalTwinWarehouse.Api.Contracts.Operations;
using DigitalTwinWarehouse.Api.Domain.Operations;
using Microsoft.AspNetCore.Mvc;
using DigitalTwinWarehouse.Api.Services.Operations;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Npgsql;

namespace DigitalTwinWarehouse.Api.Controllers;

[ApiController]
[Route("warehouses/{warehouseId}/operation-requests")]
public sealed class OperationRequestsController : ControllerBase
{
    private const string WarehouseId = "WH-001";
    private readonly WarehouseDbContext _db;

    public OperationRequestsController(WarehouseDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OperationRequestResponse>>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    public async Task<ActionResult<IReadOnlyList<OperationRequestResponse>>> GetAll(
        string warehouseId,
        CancellationToken cancellationToken
    )
    {
        if (!string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "WAREHOUSE_NOT_FOUND",
                "Warehouse not found.",
                $"Warehouse '{warehouseId}' was not found."
            );
        }

        var entities = await _db.OperationRequests
            .AsNoTracking()
            .Where(item => item.WarehouseId == WarehouseId)
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);

        var requests = entities
            .Select(OperationRequestMapper.ToResponse)
            .ToArray();

        return Ok(requests);
    }

    [HttpGet("{requestId}")]
    [ProducesResponseType<OperationRequestResponse>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    public async Task<ActionResult<OperationRequestResponse>> GetById(
        string warehouseId,
        string requestId,
        CancellationToken cancellationToken
    )
    {
        if (!string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "WAREHOUSE_NOT_FOUND",
                "Warehouse not found.",
                $"Warehouse '{warehouseId}' was not found."
            );
        }

        var normalizedRequestId = requestId.Trim().ToUpperInvariant();

        var entity = await _db.OperationRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId,
                cancellationToken);

        var request = entity is null
            ? null
            : OperationRequestMapper.ToResponse(entity);

        if (request is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        return Ok(request);
    }

    [HttpPost("{requestId}/cancel")]
    [ProducesResponseType<OperationRequestResponse>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status409Conflict
    )]
    public async Task<ActionResult<OperationRequestResponse>> Cancel(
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

        var entity = await _db.OperationRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId,
                cancellationToken);

        if (entity is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        if (entity.Status != OperationRequestStatus.PendingApproval)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                $"Operation request '{requestId}' cannot be cancelled " +
                $"because its status is {entity.Status}."
            );
        }

        var changed = await _db.OperationRequests
            .Where(item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId &&
                        item.Status == OperationRequestStatus.PendingApproval)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    item => item.Status,
                    OperationRequestStatus.Cancelled),
                cancellationToken);

        if (changed == 0)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                "The request was changed by another operation."
            );
        }

        entity.Status = OperationRequestStatus.Cancelled;
        return Ok(OperationRequestMapper.ToResponse(entity));
    }

    [HttpPost("{requestId}/reject")]
    [ProducesResponseType<OperationRequestResponse>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status400BadRequest
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status409Conflict
    )]
    public async Task<ActionResult<OperationRequestResponse>> Reject(
        string warehouseId,
        string requestId,
        RejectOperationRequestRequest body,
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

        var entity = await _db.OperationRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId,
                cancellationToken);

        if (entity is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        if (entity.Status != OperationRequestStatus.PendingApproval)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                $"Operation request '{requestId}' cannot be rejected " +
                $"because its status is {entity.Status}."
            );
        }

        if (string.IsNullOrWhiteSpace(body.RejectionReason))
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "REJECTION_REASON_REQUIRED",
                "Rejection reason is required.",
                "An administrator must provide a rejection reason."
            );
        }

        var reason = body.RejectionReason.Trim();
        var reviewedAt = DateTimeOffset.UtcNow;

        var changed = await _db.OperationRequests
            .Where(item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId &&
                        item.Status == OperationRequestStatus.PendingApproval)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.Status,
                        OperationRequestStatus.Rejected)
                    .SetProperty(item => item.RejectionReason, reason)
                    .SetProperty(item => item.ReviewedBy, "ADMIN-001")
                    .SetProperty(item => item.ReviewedAt, reviewedAt),
                cancellationToken);

        if (changed == 0)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                "The request was changed by another operation."
            );
        }

        entity.Status = OperationRequestStatus.Rejected;
        entity.RejectionReason = reason;
        entity.ReviewedBy = "ADMIN-001";
        entity.ReviewedAt = reviewedAt;

        return Ok(OperationRequestMapper.ToResponse(entity));
    }

    [HttpPost("{requestId}/approve")]
    [ProducesResponseType<OperationRequestResponse>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status409Conflict
    )]
    public async Task<ActionResult<OperationRequestResponse>> Approve(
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

        var entity = await _db.OperationRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId,
                cancellationToken);

        if (entity is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        if (entity.Status != OperationRequestStatus.PendingApproval)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                $"Operation request '{requestId}' cannot be approved " +
                $"because its status is {entity.Status}."
            );
        }

        var reviewedAt = DateTimeOffset.UtcNow;

        var changed = await _db.OperationRequests
            .Where(item => item.WarehouseId == WarehouseId &&
                        item.RequestId == normalizedRequestId &&
                        item.Status == OperationRequestStatus.PendingApproval)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.Status,
                        OperationRequestStatus.Approved)
                    .SetProperty(item => item.ReviewedBy, "ADMIN-001")
                    .SetProperty(item => item.ReviewedAt, reviewedAt),
                cancellationToken);

        if (changed == 0)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                "The request was changed by another operation."
            );
        }

        entity.Status = OperationRequestStatus.Approved;
        entity.ReviewedBy = "ADMIN-001";
        entity.ReviewedAt = reviewedAt;

        return Ok(OperationRequestMapper.ToResponse(entity));
    }

    [HttpPost("{requestId}/apply")]
    [ProducesResponseType<OperationRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OperationRequestResponse>> Apply(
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

            if (request.OperationType != OperationType.Move ||
                request.FromSlotId is null ||
                request.ToSlotId is null)
            {
                return CreateError(
                    StatusCodes.Status409Conflict,
                    "OPERATION_NOT_SUPPORTED",
                    "This operation cannot be applied yet.",
                    "Only complete Move requests are supported."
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

            if (warehouse.StateVersion != request.ExpectedWarehouseVersion)
            {
                return CreateError(
                    StatusCodes.Status409Conflict,
                    "VERSION_CONFLICT",
                    "Warehouse state has changed.",
                    $"Expected {request.ExpectedWarehouseVersion}, " +
                    $"but current state version is {warehouse.StateVersion}."
                );
            }

            var box = await _db.Boxes.SingleOrDefaultAsync(
                item => item.BoxId == request.BoxId &&
                        item.WarehouseId == WarehouseId,
                cancellationToken);

            if (box is null)
            {
                return CreateError(
                    StatusCodes.Status404NotFound,
                    "BOX_NOT_FOUND",
                    "Box not found.",
                    $"Box '{request.BoxId}' was not found."
                );
            }

            if (box.Status != BoxStatus.Stored ||
                !string.Equals(
                    box.CurrentSlotId,
                    request.FromSlotId,
                    StringComparison.OrdinalIgnoreCase))
            {
                return CreateError(
                    StatusCodes.Status409Conflict,
                    "SOURCE_SLOT_CHANGED",
                    "Box state has changed.",
                    "The box is no longer stored in the requested source slot."
                );
            }

            var targetSlot = await _db.Slots.AsNoTracking()
                .SingleOrDefaultAsync(
                    item => item.SlotId == request.ToSlotId,
                    cancellationToken);

            if (targetSlot is null)
            {
                return CreateError(
                    StatusCodes.Status404NotFound,
                    "SLOT_NOT_FOUND",
                    "Target slot not found.",
                    $"Slot '{request.ToSlotId}' was not found."
                );
            }

            if (targetSlot.Status != SlotStatus.Active ||
                await _db.Boxes.AnyAsync(
                    item => item.CurrentSlotId == request.ToSlotId,
                    cancellationToken))
            {
                return CreateError(
                    StatusCodes.Status409Conflict,
                    "TARGET_SLOT_UNAVAILABLE",
                    "Target slot is unavailable.",
                    "The target slot is blocked or occupied."
                );
            }

            var appliedAt = DateTimeOffset.UtcNow;

            box.CurrentSlotId = request.ToSlotId;
            box.Version++;
            box.UpdatedAt = appliedAt;

            warehouse.StateVersion++;
            warehouse.UpdatedAt = appliedAt;

            request.Status = OperationRequestStatus.Applied;
            request.AppliedAt = appliedAt;

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(OperationRequestMapper.ToResponse(request));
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

    [HttpPost]
    [ProducesResponseType<OperationRequestResponse>(
        StatusCodes.Status201Created
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status400BadRequest
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status409Conflict
    )]
    public async Task<ActionResult<OperationRequestResponse>> Create(
        string warehouseId,
        CreateOperationRequestRequest request,
        CancellationToken cancellationToken
    )
    {
        if (!string.Equals(
                warehouseId,
                WarehouseId,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "WAREHOUSE_NOT_FOUND",
                "Warehouse not found.",
                $"Warehouse '{warehouseId}' was not found."
            );
        }

        if (request.OperationType != OperationType.Move)
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "OPERATION_TYPE_NOT_SUPPORTED",
                "Operation type is not supported yet.",
                "The current contract prototype accepts Move requests only."
            );
        }

        if (string.IsNullOrWhiteSpace(request.BoxId) ||
            string.IsNullOrWhiteSpace(request.FromSlotId) ||
            string.IsNullOrWhiteSpace(request.ToSlotId))
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "INVALID_OPERATION_REQUEST",
                "Operation request is invalid.",
                "Move requires boxId, fromSlotId and toSlotId."
            );
        }

        if (string.Equals(
                request.FromSlotId,
                request.ToSlotId,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "INVALID_OPERATION_REQUEST",
                "Operation request is invalid.",
                "The target slot must differ from the current slot."
            );
        }

        if (!Guid.TryParse(request.IdempotencyKey, out _))
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "INVALID_IDEMPOTENCY_KEY",
                "Idempotency key is invalid.",
                "idempotencyKey must be a UUID."
            );
        }

        var warehouse = await _db.Warehouses
            .AsNoTracking()
            .SingleOrDefaultAsync(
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

        if (request.ExpectedWarehouseVersion != warehouse.StateVersion)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "VERSION_CONFLICT",
                "Warehouse version conflict.",
                $"Expected version {request.ExpectedWarehouseVersion}, " +
                $"but current version is {warehouse.StateVersion}."
            );
        }

        var boxId = request.BoxId.Trim().ToUpperInvariant();
        var fromSlotId = request.FromSlotId!.Trim().ToUpperInvariant();

        var box = await _db.Boxes
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.BoxId == boxId &&
                        item.WarehouseId == WarehouseId,
                cancellationToken);

        if (box is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "BOX_NOT_FOUND",
                "Box not found.",
                $"Box '{boxId}' was not found."
            );
        }

        if (!string.Equals(
                box.CurrentSlotId,
                fromSlotId,
                StringComparison.OrdinalIgnoreCase))
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "SOURCE_SLOT_CHANGED",
                "Box location has changed.",
                $"Box '{boxId}' is currently in '{box.CurrentSlotId}'."
            );
        }

        var toSlotId = request.ToSlotId!.Trim().ToUpperInvariant();

        var targetSlot = await _db.Slots
            .AsNoTracking()
            .SingleOrDefaultAsync(
                slot => slot.SlotId == toSlotId,
                cancellationToken);

        if (targetSlot is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "SLOT_NOT_FOUND",
                "Target slot not found.",
                $"Slot '{toSlotId}' was not found."
            );
        }

        if (targetSlot.Status != SlotStatus.Active)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "SLOT_UNAVAILABLE",
                "Target slot is unavailable.",
                $"Slot '{toSlotId}' is not active."
            );
        }

        if (await _db.Boxes.AnyAsync(
                item => item.CurrentSlotId == toSlotId,
                cancellationToken))
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "SLOT_OCCUPIED",
                "Target slot is occupied.",
                $"Slot '{toSlotId}' already contains a box."
            );
        }

        var response = new OperationRequestResponse(
            $"REQ-{Guid.NewGuid():N}".ToUpperInvariant(),
            WarehouseId,
            OperationType.Move,
            request.BoxId.Trim().ToUpperInvariant(),
            request.FromSlotId.Trim().ToUpperInvariant(),
            request.ToSlotId.Trim().ToUpperInvariant(),
            null,
            request.Description,
            request.Reason,
            "EMPLOYEE-001",
            null,
            OperationRequestStatus.PendingApproval,
            null,
            DateTimeOffset.UtcNow,
            null,
            null,
            request.ExpectedWarehouseVersion
        );

        var persistedRequest = new OperationRequest
        {
            RequestId = response.RequestId,
            WarehouseId = response.WarehouseId,
            OperationType = response.OperationType,
            BoxId = response.BoxId,
            FromSlotId = response.FromSlotId,
            ToSlotId = response.ToSlotId,
            Quantity = null, // Move 按整箱处理
            Description = response.Description,
            Reason = response.Reason,
            RequestedBy = response.RequestedBy,
            Status = response.Status,
            IdempotencyKey = Guid.Parse(request.IdempotencyKey),
            ExpectedWarehouseVersion = response.ExpectedWarehouseVersion,
            CreatedAt = response.CreatedAt
        };

        _db.OperationRequests.Add(persistedRequest);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_CONFLICT",
                "Operation request conflicts with an existing request.",
                "This box already has an active request, or the idempotency key was used."
            );
        }

        return StatusCode(
            StatusCodes.Status201Created,
            response
        );
    }

    private ObjectResult CreateError(
        int status,
        string code,
        string title,
        string detail
    )
    {
        return StatusCode(
            status,
            new ApiErrorResponse
            {
                Code = code,
                Status = status,
                Title = title,
                Detail = detail
            }
        );
    }
}