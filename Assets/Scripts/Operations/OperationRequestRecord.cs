using System;
using UnityEngine;

[Serializable]
public sealed class OperationRequestRecord
{
    [SerializeField] private string requestId;

    [SerializeField]
    private OperationType operationType =
        OperationType.Unknown;

    [SerializeField]
    private OperationStatus status =
        OperationStatus.Draft;

    [SerializeField] private string boxId;
    [SerializeField] private string fromSlotId;
    [SerializeField] private string toSlotId;

    [SerializeField] private string requestedBy;
    [SerializeField] private string approvedBy;
    [SerializeField] private string rejectionReason;

    [SerializeField] private string idempotencyKey;
    [SerializeField] private long expectedWarehouseVersion;

    [SerializeField] private string createdAt;
    [SerializeField] private string reviewedAt;
    [SerializeField] private string appliedAt;

    public string RequestId => requestId;

    public OperationType OperationType => operationType;
    public OperationStatus Status => status;

    public string BoxId => boxId;
    public string FromSlotId => fromSlotId;
    public string ToSlotId => toSlotId;

    public string RequestedBy => requestedBy;
    public string ApprovedBy => approvedBy;
    public string RejectionReason => rejectionReason;

    public string IdempotencyKey => idempotencyKey;
    public long ExpectedWarehouseVersion =>
        expectedWarehouseVersion;

    public string CreatedAt => createdAt;
    public string ReviewedAt => reviewedAt;
    public string AppliedAt => appliedAt;
    public static OperationRequestRecord CreateMove(
        string boxId,
        string fromSlotId,
        string toSlotId,
        string requestedBy,
        long expectedWarehouseVersion)
    {
        string requestToken =
            Guid.NewGuid().ToString("N").ToUpperInvariant();

        return new OperationRequestRecord
        {
            requestId = $"REQ-{requestToken}",
            operationType = OperationType.Move,
            status = OperationStatus.Draft,

            boxId = NormalizeId(boxId),
            fromSlotId = NormalizeId(fromSlotId),
            toSlotId = NormalizeId(toSlotId),

            requestedBy = requestedBy?.Trim() ?? string.Empty,
            approvedBy = string.Empty,
            rejectionReason = string.Empty,

            idempotencyKey = requestToken,
            expectedWarehouseVersion = expectedWarehouseVersion,

            createdAt = DateTime.UtcNow.ToString("O"),
            reviewedAt = string.Empty,
            appliedAt = string.Empty
        };
    }

    public bool TryValidate(out string error)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            error = "Request ID is required.";
            return false;
        }

        if (operationType == OperationType.Unknown)
        {
            error = "Operation type is required.";
            return false;
        }

        if (status == OperationStatus.Unknown)
        {
            error = "Operation status is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(boxId))
        {
            error = "Box ID is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(requestedBy))
        {
            error = "Requested-by user is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            error = "Idempotency key is required.";
            return false;
        }

        if (expectedWarehouseVersion < 0)
        {
            error = "Warehouse version cannot be negative.";
            return false;
        }

        if (operationType == OperationType.Inbound &&
            string.IsNullOrWhiteSpace(toSlotId))
        {
            error = "Inbound operation requires a target slot.";
            return false;
        }

        if (operationType == OperationType.Outbound &&
            string.IsNullOrWhiteSpace(fromSlotId))
        {
            error = "Outbound operation requires a source slot.";
            return false;
        }

        if (operationType == OperationType.Move)
        {
            if (string.IsNullOrWhiteSpace(fromSlotId))
            {
                error = "Move operation requires a source slot.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(toSlotId))
            {
                error = "Move operation requires a target slot.";
                return false;
            }

            if (string.Equals(
                    fromSlotId,
                    toSlotId,
                    StringComparison.OrdinalIgnoreCase))
            {
                error =
                    "Source slot and target slot must be different.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    internal bool TrySubmitForApproval(
        out string error)
    {
        if (!TryValidate(out error))
        {
            return false;
        }

        if (status != OperationStatus.Draft)
        {
            error =
                "Only a draft request can be submitted " +
                "for approval.";

            return false;
        }

        status = OperationStatus.PendingApproval;

        error = string.Empty;
        return true;
    }

    private static string NormalizeId(string value)
    {
        return value?.Trim().ToUpperInvariant() ??
               string.Empty;
    }
}