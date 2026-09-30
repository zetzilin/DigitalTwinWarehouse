namespace DigitalTwinWarehouse.Api.Domain.Operations;

public enum OperationRequestStatus
{
    Draft = 1,
    PendingApproval = 2,
    Approved = 3,
    Rejected = 4,
    Applying = 5,
    Applied = 6,
    Failed = 7,
    Cancelled = 8
}