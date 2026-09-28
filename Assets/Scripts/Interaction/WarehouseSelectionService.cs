using System;
using UnityEngine;

public sealed class WarehouseSelectionService : MonoBehaviour
{
    public event Action<WarehouseSelection> SelectionChanged;

    public WarehouseSelection Current { get; private set; } =
        WarehouseSelection.None;

    public void SelectGroup(ShelfGroupInfo group)
    {
        if (group == null)
        {
            ClearSelection();
            return;
        }

        SetSelection(
            WarehouseSelectionType.Group,
            group.GroupId,
            group
        );
    }

    public void SelectRack(RackIdentity rack)
    {
        if (rack == null)
        {
            ClearSelection();
            return;
        }

        SetSelection(
            WarehouseSelectionType.Rack,
            rack.RackId,
            rack
        );
    }

    public void SelectSlot(SlotIdentity slot)
    {
        if (slot == null)
        {
            ClearSelection();
            return;
        }

        SetSelection(
            WarehouseSelectionType.Slot,
            slot.SlotId,
            slot
        );
    }

    public void SelectBox(BoxIdentity box)
    {
        if (box == null)
        {
            ClearSelection();
            return;
        }

        SetSelection(
            WarehouseSelectionType.Box,
            box.BoxId,
            box
        );
    }

    public void ClearSelection()
    {
        Current = WarehouseSelection.None;
        SelectionChanged?.Invoke(Current);

        Debug.Log("Selection cleared.");
    }

    private void SetSelection(
        WarehouseSelectionType type,
        string id,
        Component source
    )
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogError(
                $"Cannot select {type}: ID is empty.",
                source
            );
            return;
        }

        Current = new WarehouseSelection(
            type,
            id,
            source
        );

        SelectionChanged?.Invoke(Current);

        Debug.Log(
            $"Selected {type}: {id}",
            source
        );
    }
}