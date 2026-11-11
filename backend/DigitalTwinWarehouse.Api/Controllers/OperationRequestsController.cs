using System.Security.Claims;
using DigitalTwinWarehouse.Api.Domain.Accounts;
using Microsoft.AspNetCore.Authorization;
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
    private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private const string WarehouseId = "WH-001";
    private readonly WarehouseDbContext _db;
    private readonly OperationApplyService _applyService;

    public OperationRequestsController(
        WarehouseDbContext db,
        OperationApplyService applyService
    )
    {
        _db = db;
        _applyService = applyService;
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

        if (entity.RequestedBy != ActorId)
        {
            return Forbid();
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

    [Authorize(Roles = WarehouseRoles.Admin)]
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

        if (entity.RequestedBy == ActorId)
        {
            return Forbid();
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
                    .SetProperty(item => item.ReviewedBy, ActorId)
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
        entity.ReviewedBy = ActorId;
        entity.ReviewedAt = reviewedAt;

        return Ok(OperationRequestMapper.ToResponse(entity));
    }

    [Authorize(Roles = WarehouseRoles.Admin)]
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

        if (entity.RequestedBy == ActorId)
        {
            return Forbid();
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
                    .SetProperty(item => item.ReviewedBy, ActorId)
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
        entity.ReviewedBy = ActorId;
        entity.ReviewedAt = reviewedAt;

        return Ok(OperationRequestMapper.ToResponse(entity));
    }

    [Authorize(Roles = WarehouseRoles.Admin)]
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
        var result = await _applyService.ApplyAsync(
            warehouseId,
            requestId,
            cancellationToken
        );

        if (result.Request is not null)
        {
            return Ok(result.Request);
        }

        var error = result.Error
            ?? throw new InvalidOperationException(
                "Apply service returned neither a request nor an error."
            );

        return CreateError(
            error.StatusCode,
            error.Code,
            error.Title,
            error.Detail
        );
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

        var inbound = request.OperationType == OperationType.Inbound;
        var outbound = request.OperationType == OperationType.Outbound;
        if (!inbound && !outbound && request.OperationType != OperationType.Move)
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "OPERATION_TYPE_NOT_SUPPORTED",
                "Operation type is not supported yet.",
                "Only Inbound, Move and Outbound requests are supported."
            );
        }

        if ((!outbound && (string.IsNullOrWhiteSpace(request.ToSlotId) ||
                           request.ToSlotId.Trim().Length > 32)) ||
            (outbound && !string.IsNullOrWhiteSpace(request.ToSlotId)) ||
            (!inbound && (string.IsNullOrWhiteSpace(request.BoxId) ||
                          string.IsNullOrWhiteSpace(request.FromSlotId))) ||
            (inbound && (string.IsNullOrWhiteSpace(request.DisplayName) ||
                         request.DisplayName.Trim().Length > 200 ||
                         string.IsNullOrWhiteSpace(request.Category) ||
                         request.Category.Trim().Length > 100 ||
                         request.Quantity is null or <= 0)))
        {
            return CreateError(
                StatusCodes.Status400BadRequest,
                "INVALID_OPERATION_REQUEST",
                "Operation request is invalid.",
                inbound ? "Inbound requires a box name, category, positive quantity and target slot." 
                    : outbound ? "Outbound requires boxId and fromSlotId without a target slot."
                    : "Move requires boxId, fromSlotId and toSlotId."
            );
        }

        if (request.OperationType == OperationType.Move && string.Equals(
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

        if (inbound || outbound)
        {
            var requestKey = Guid.Parse(request.IdempotencyKey);
            var existing = await _db.OperationRequests.AsNoTracking()
                .SingleOrDefaultAsync(item => item.RequestedBy == ActorId &&
                                              item.IdempotencyKey == requestKey,
                    cancellationToken);

            if (existing is not null)
            {
                var sameDetails = inbound
                    ? existing.DisplayName == request.DisplayName!.Trim() &&
                      existing.Category == request.Category!.Trim() &&
                      existing.Quantity == request.Quantity &&
                      existing.ToSlotId == request.ToSlotId!.Trim().ToUpperInvariant()
                    : existing.BoxId == request.BoxId!.Trim().ToUpperInvariant() &&
                      existing.FromSlotId == request.FromSlotId!.Trim().ToUpperInvariant();

                if (existing.OperationType == request.OperationType &&
                    existing.WarehouseId == WarehouseId &&
                    existing.Reason == request.Reason &&
                    sameDetails)
                {
                    return Ok(OperationRequestMapper.ToResponse(existing));
                }

                return CreateError(
                    StatusCodes.Status409Conflict,
                    "REQUEST_CONFLICT",
                    "Idempotency key was already used.",
                    "The same key cannot be used for a different request.");
            }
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

        // The request UUID gives inbound boxes a stable, server-generated ID.
        var boxId = inbound
            ? $"BOX-{Guid.Parse(request.IdempotencyKey):N}"[..32].ToUpperInvariant()
            : request.BoxId!.Trim().ToUpperInvariant();
        var fromSlotId = inbound ? null : request.FromSlotId!.Trim().ToUpperInvariant();

        if (!inbound)
        {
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
            if (box.Status != BoxStatus.Stored || !string.Equals(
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
        }

        var toSlotId = outbound ? null : request.ToSlotId!.Trim().ToUpperInvariant();

        if (!outbound)
        {
            var targetSlot = await _db.Slots
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    slot => slot.SlotId == toSlotId && _db.Racks.Any(rack => rack.RackId == slot.RackId && _db.WarehouseGroups.Any(group => group.GroupId == rack.GroupId && group.WarehouseId == WarehouseId)),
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
        }

        var response = new OperationRequestResponse(
            $"REQ-{Guid.NewGuid():N}".ToUpperInvariant(),
            WarehouseId,
            request.OperationType,
            boxId,
            fromSlotId,
            toSlotId,
            inbound ? request.DisplayName!.Trim() : null,
            request.Description,
            request.Reason,
            ActorId,
            null,
            OperationRequestStatus.PendingApproval,
            null,
            DateTimeOffset.UtcNow,
            null,
            null,
            request.ExpectedWarehouseVersion,
            Quantity: inbound ? request.Quantity : null,
            Category: inbound ? request.Category!.Trim() : null
        );

        var persistedRequest = new OperationRequest
        {
            RequestId = response.RequestId,
            WarehouseId = response.WarehouseId,
            OperationType = response.OperationType,
            BoxId = response.BoxId,
            FromSlotId = response.FromSlotId,
            ToSlotId = response.ToSlotId,
            Quantity = response.Quantity,
            DisplayName = response.DisplayName,
            Category = response.Category,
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