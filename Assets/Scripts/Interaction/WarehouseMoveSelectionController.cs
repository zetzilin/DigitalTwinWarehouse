using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WarehouseMoveSelectionController : MonoBehaviour
{
    public event Action<BoxIdentity> SelectionStarted;
    public event Action SelectionCancelled;
    public event Action<MoveSelectionPayload> SelectionCompleted;

    [Header("References")]
    [SerializeField] private WarehouseRegistry registry;
    [SerializeField]
    private WarehouseSpatialNavigator spatialNavigator;

#if UNITY_EDITOR
    [Header("Editor Test")]
    [SerializeField] private string editorTestBoxId = "BOX-000002";
    [SerializeField]
    private string editorTestTargetSlotId =
    "G3-R05-L03-P03";
#endif

    public bool IsSelecting { get; private set; }
    public BoxIdentity SelectedBox { get; private set; }
    public SlotIdentity PreviewedTarget { get; private set; }

    public bool BeginSelection(string boxId)
    {
        if (!ValidateConfiguration())
        {
            return false;
        }

        string normalizedBoxId =
            NormalizeId(boxId);

        if (!registry.TryGetBox(
                normalizedBoxId,
                out BoxIdentity box))
        {
            Debug.LogWarning(
                $"Cannot begin move selection. " +
                $"Box not found: {normalizedBoxId}",
                this
            );

            return false;
        }

        if (!spatialNavigator.TryNavigateToTarget(
        box.BoxId))
        {
            Debug.LogWarning(
                $"Cannot focus move source box: " +
                $"{box.BoxId}",
                this
            );

            return false;
        }

        IsSelecting = true;
        SelectedBox = box;
        PreviewedTarget = null;

        SelectionStarted?.Invoke(box);

        Debug.Log(
            $"Move selection started: {box.BoxId}",
            this
        );

        return true;
    }

    public void CancelSelection()
    {
        if (!IsSelecting)
        {
            return;
        }

        string boxId =
            SelectedBox != null
                ? SelectedBox.BoxId
                : string.Empty;

        IsSelecting = false;
        SelectedBox = null;
        PreviewedTarget = null;

        SelectionCancelled?.Invoke();

        Debug.Log(
            $"Move selection cancelled: {boxId}",
            this
        );
    }

    public bool TryGetValidTarget(
        string slotId,
        out SlotIdentity targetSlot,
        out string error)
    {
        targetSlot = null;

        if (!IsSelecting || SelectedBox == null)
        {
            error =
                "Move selection has not been started.";

            return false;
        }

        string normalizedSlotId =
            NormalizeId(slotId);

        if (string.IsNullOrEmpty(normalizedSlotId))
        {
            error = "Target slot ID is required.";
            return false;
        }

        if (!registry.TryGetSlot(
                normalizedSlotId,
                out targetSlot))
        {
            error =
                $"Target slot was not found: " +
                $"{normalizedSlotId}";

            return false;
        }

        string fromSlotId =
            SelectedBox.CurrentSlotId;

        if (string.IsNullOrWhiteSpace(fromSlotId))
        {
            targetSlot = null;
            error =
                "Selected box has no current slot.";

            return false;
        }

        if (string.Equals(
                fromSlotId,
                targetSlot.SlotId,
                StringComparison.OrdinalIgnoreCase))
        {
            targetSlot = null;
            error =
                "Target slot must be different " +
                "from the current slot.";

            return false;
        }

        BoxIdentity occupant =
            targetSlot.GetComponentInChildren<BoxIdentity>(
                true
            );

        if (occupant != null)
        {
            targetSlot = null;
            error =
                $"Target slot is occupied by " +
                $"{occupant.BoxId}.";

            return false;
        }

        error = string.Empty;
        return true;
    }

    public bool TryPreviewTarget(
    string slotId,
    out string error)
    {
        PreviewedTarget = null;

        if (!TryGetValidTarget(
                slotId,
                out SlotIdentity targetSlot,
                out error))
        {
            return false;
        }

        if (!spatialNavigator.TryNavigateToTarget(
                targetSlot.SlotId))
        {
            error =
                $"Cannot focus target slot: " +
                $"{targetSlot.SlotId}";

            return false;
        }

        PreviewedTarget = targetSlot;

        Debug.Log(
            $"Move target previewed: " +
            $"{targetSlot.SlotId}",
            targetSlot
        );

        error = string.Empty;
        return true;
    }

    public bool TryCompleteSelection(
        string slotId,
        out MoveSelectionPayload payload,
        out string error)
    {
        payload = null;

        if (!TryGetValidTarget(
                slotId,
                out SlotIdentity targetSlot,
                out error))
        {
            return false;
        }

        BoxIdentity selectedBox = SelectedBox;

        payload = new MoveSelectionPayload(
            selectedBox.BoxId,
            selectedBox.CurrentSlotId,
            targetSlot.SlotId
        );

        IsSelecting = false;
        SelectedBox = null;
        PreviewedTarget = null;

        SelectionCompleted?.Invoke(payload);

        Debug.Log(
            $"Move selection completed: " +
            $"{payload.BoxId}, " +
            $"{payload.FromSlotId} -> " +
            $"{payload.ToSlotId}",
            this
        );

        return true;
    }

    private bool ValidateConfiguration()
    {
        if (registry == null)
        {
            Debug.LogError(
                "Warehouse Registry is not assigned.",
                this
            );

            return false;
        }

        if (spatialNavigator == null)
        {
            Debug.LogError(
                "Spatial Navigator is not assigned.",
                this
            );

            return false;
        }

        return true;
    }

    private static string NormalizeId(string value)
    {
        return value?.Trim().ToUpperInvariant() ??
               string.Empty;
    }

#if UNITY_EDITOR
    [ContextMenu("Move Selection/Test Begin")]
    private void TestBeginSelection()
    {
        BeginSelection(editorTestBoxId);
    }

    [ContextMenu("Move Selection/Test Cancel")]
    private void TestCancelSelection()
    {
        CancelSelection();
    }
    [ContextMenu("Move Selection/Test Target Validation")]
    private void TestTargetValidation()
    {
        if (TryGetValidTarget(
                editorTestTargetSlotId,
                out SlotIdentity targetSlot,
                out string error))
        {
            Debug.Log(
                $"Move target is valid: " +
                $"{targetSlot.SlotId}",
                targetSlot
            );

            return;
        }

        Debug.LogWarning(
            $"Move target is invalid: {error}",
            this
        );
    }

    [ContextMenu("Move Selection/Test Preview Target")]
    private void TestPreviewTarget()
    {
        if (TryPreviewTarget(
                editorTestTargetSlotId,
                out string error))
        {
            return;
        }

        Debug.LogWarning(
            $"Move target preview failed: {error}",
            this
        );
    }

    [ContextMenu("Move Selection/Test Complete")]
    private void TestCompleteSelection()
    {
        if (TryCompleteSelection(
                editorTestTargetSlotId,
                out MoveSelectionPayload payload,
                out string error))
        {
            Debug.Log(
                $"Payload created: " +
                $"BoxId={payload.BoxId}, " +
                $"FromSlotId={payload.FromSlotId}, " +
                $"ToSlotId={payload.ToSlotId}",
                this
            );

            return;
        }

        Debug.LogWarning(
            $"Move selection was not completed: {error}",
            this
        );
    }
#endif
}