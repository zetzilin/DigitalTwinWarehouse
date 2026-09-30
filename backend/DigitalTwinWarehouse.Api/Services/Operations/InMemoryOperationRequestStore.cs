using DigitalTwinWarehouse.Api.Contracts.Operations;
using DigitalTwinWarehouse.Api.Domain.Operations;

namespace DigitalTwinWarehouse.Api.Services.Operations;

public sealed class InMemoryOperationRequestStore
{
    private readonly object _sync = new();
    private readonly List<OperationRequestResponse> _requests = [];

    public void Add(OperationRequestResponse request)
    {
        lock (_sync)
        {
            _requests.Add(request);
        }
    }

    public bool Update(OperationRequestResponse updatedRequest)
    {
        lock (_sync)
        {
            var index = _requests.FindIndex(request =>
                string.Equals(
                    request.WarehouseId,
                    updatedRequest.WarehouseId,
                    StringComparison.OrdinalIgnoreCase
                ) &&
                string.Equals(
                    request.RequestId,
                    updatedRequest.RequestId,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (index < 0)
            {
                return false;
            }

            _requests[index] = updatedRequest;
            return true;
        }
    }

    public IReadOnlyList<OperationRequestResponse> GetForWarehouse(
        string warehouseId
    )
    {
        lock (_sync)
        {
            return _requests
                .Where(request =>
                    string.Equals(
                        request.WarehouseId,
                        warehouseId,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .OrderByDescending(request => request.CreatedAt)
                .ToArray();
        }
    }

    public OperationRequestResponse? GetById(
        string warehouseId,
        string requestId
    )
    {
        lock (_sync)
        {
            return _requests.FirstOrDefault(request =>
                string.Equals(
                    request.WarehouseId,
                    warehouseId,
                    StringComparison.OrdinalIgnoreCase
                ) &&
                string.Equals(
                    request.RequestId,
                    requestId,
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }
    }

    public IReadOnlyList<OperationRequestResponse> GetPendingForWarehouse(
        string warehouseId
    )
    {
        lock (_sync)
        {
            return _requests
                .Where(request =>
                    string.Equals(
                        request.WarehouseId,
                        warehouseId,
                        StringComparison.OrdinalIgnoreCase
                    ) &&
                    request.Status ==
                        OperationRequestStatus.PendingApproval
                )
                .OrderBy(request => request.CreatedAt)
                .ToArray();
        }
    }
}