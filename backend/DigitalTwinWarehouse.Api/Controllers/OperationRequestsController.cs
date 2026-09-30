using DigitalTwinWarehouse.Api.Contracts.Common;
using DigitalTwinWarehouse.Api.Contracts.Operations;
using DigitalTwinWarehouse.Api.Domain.Operations;
using Microsoft.AspNetCore.Mvc;
using DigitalTwinWarehouse.Api.Services.Operations;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;

namespace DigitalTwinWarehouse.Api.Controllers;

[ApiController]
[Route("warehouses/{warehouseId}/operation-requests")]
public sealed class OperationRequestsController : ControllerBase
{
    private const string WarehouseId = "WH-001";
    private const long CurrentWarehouseVersion = 1;
    private readonly WarehouseDbContext _db;
    private readonly InMemoryOperationRequestStore _requestStore;

    public OperationRequestsController(
        WarehouseDbContext db,
        InMemoryOperationRequestStore requestStore
    )
    {
        _db = db;
        _requestStore = requestStore;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OperationRequestResponse>>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    public ActionResult<IReadOnlyList<OperationRequestResponse>> GetAll(
        string warehouseId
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

        var requests = _requestStore.GetForWarehouse(WarehouseId);

        return Ok(requests);
    }

    [HttpGet("{requestId}")]
    [ProducesResponseType<OperationRequestResponse>(
        StatusCodes.Status200OK
    )]
    [ProducesResponseType<ApiErrorResponse>(
        StatusCodes.Status404NotFound
    )]
    public ActionResult<OperationRequestResponse> GetById(
        string warehouseId,
        string requestId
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

        var request = _requestStore.GetById(
            WarehouseId,
            requestId
        );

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
    public ActionResult<OperationRequestResponse> Cancel(
        string warehouseId,
        string requestId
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

        var request = _requestStore.GetById(
            WarehouseId,
            requestId
        );

        if (request is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        if (request.Status != OperationRequestStatus.PendingApproval)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                $"Operation request '{requestId}' cannot be cancelled " +
                $"because its status is {request.Status}."
            );
        }

        var cancelledRequest = request with
        {
            Status = OperationRequestStatus.Cancelled
        };

        _requestStore.Update(cancelledRequest);

        return Ok(cancelledRequest);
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
    public ActionResult<OperationRequestResponse> Reject(
        string warehouseId,
        string requestId,
        RejectOperationRequestRequest body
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

        var request = _requestStore.GetById(
            WarehouseId,
            requestId
        );

        if (request is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        if (request.Status != OperationRequestStatus.PendingApproval)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                $"Operation request '{requestId}' cannot be rejected " +
                $"because its status is {request.Status}."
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

        var rejectedRequest = request with
        {
            Status = OperationRequestStatus.Rejected,
            RejectionReason = body.RejectionReason.Trim(),
            ReviewedBy = "ADMIN-001",
            ReviewedAt = DateTimeOffset.UtcNow
        };

        _requestStore.Update(rejectedRequest);

        return Ok(rejectedRequest);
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
    public ActionResult<OperationRequestResponse> Approve(
        string warehouseId,
        string requestId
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

        var request = _requestStore.GetById(
            WarehouseId,
            requestId
        );

        if (request is null)
        {
            return CreateError(
                StatusCodes.Status404NotFound,
                "OPERATION_REQUEST_NOT_FOUND",
                "Operation request not found.",
                $"Operation request '{requestId}' was not found."
            );
        }

        if (request.Status != OperationRequestStatus.PendingApproval)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "REQUEST_NOT_PENDING",
                "Operation request is not pending.",
                $"Operation request '{requestId}' cannot be approved " +
                $"because its status is {request.Status}."
            );
        }

        var approvedRequest = request with
        {
            Status = OperationRequestStatus.Approved,
            ReviewedBy = "ADMIN-001",
            ReviewedAt = DateTimeOffset.UtcNow
        };

        _requestStore.Update(approvedRequest);

        return Ok(approvedRequest);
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
    public ActionResult<OperationRequestResponse> Create(
        string warehouseId,
        CreateOperationRequestRequest request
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

        if (request.ExpectedWarehouseVersion !=
            CurrentWarehouseVersion)
        {
            return CreateError(
                StatusCodes.Status409Conflict,
                "VERSION_CONFLICT",
                "Warehouse version conflict.",
                $"Expected version {request.ExpectedWarehouseVersion}, " +
                $"but current version is {CurrentWarehouseVersion}."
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

        _requestStore.Add(response);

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