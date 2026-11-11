using DigitalTwinWarehouse.Api.Contracts.Operations;
using DigitalTwinWarehouse.Api.Domain.Operations;

namespace DigitalTwinWarehouse.Api.Services.Operations;

public static class OperationRequestMapper
{
    public static OperationRequestResponse ToResponse(
        OperationRequest request)
    {
        return new OperationRequestResponse(
            request.RequestId,
            request.WarehouseId,
            request.OperationType,
            request.BoxId,
            request.FromSlotId,
            request.ToSlotId,
            request.DisplayName,
            request.Description,
            request.Reason,
            request.RequestedBy,
            request.ReviewedBy,
            request.Status,
            request.RejectionReason,
            request.CreatedAt,
            request.ReviewedAt,
            request.AppliedAt,
            request.ExpectedWarehouseVersion,
            request.Quantity,
            request.FailureReason,
            request.Category
        );
    }
}