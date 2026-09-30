namespace DigitalTwinWarehouse.Api.Contracts.Operations;

public sealed record RejectOperationRequestRequest(
    string RejectionReason
);