using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WarehouseRegistry : MonoBehaviour
{
    private readonly Dictionary<string, RackIdentity> racks =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, SlotIdentity> slots =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, BoxIdentity> boxes =
        new(StringComparer.OrdinalIgnoreCase);

    public int RackCount => racks.Count;
    public int SlotCount => slots.Count;
    public int BoxCount => boxes.Count;

    private void Awake()
    {
        Rebuild();
    }

    [ContextMenu("Rebuild Registry")]
    public void Rebuild()
    {
        racks.Clear();
        slots.Clear();
        boxes.Clear();

        RackIdentity[] rackObjects =
            FindObjectsByType<RackIdentity>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        SlotIdentity[] slotObjects =
            FindObjectsByType<SlotIdentity>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        BoxIdentity[] boxObjects =
            FindObjectsByType<BoxIdentity>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (RackIdentity rack in rackObjects)
        {
            Register(
                racks,
                rack.RackId,
                rack,
                "Rack"
            );
        }

        foreach (SlotIdentity slot in slotObjects)
        {
            Register(
                slots,
                slot.SlotId,
                slot,
                "Slot"
            );
        }

        foreach (BoxIdentity box in boxObjects)
        {
            RegisterBox(box);
        }

        Debug.Log(
            $"Warehouse Registry: " +
            $"{RackCount} racks, " +
            $"{SlotCount} slots, " +
            $"{BoxCount} boxes."
        );
    }

    public bool TryGetRack(
        string rackId,
        out RackIdentity rack
    )
    {
        return racks.TryGetValue(rackId, out rack);
    }

    public bool TryGetSlot(
        string slotId,
        out SlotIdentity slot
    )
    {
        return slots.TryGetValue(slotId, out slot);
    }

    public bool TryGetBox(
        string boxId,
        out BoxIdentity box
    )
    {
        return boxes.TryGetValue(boxId, out box);
    }

    public bool RegisterBox(BoxIdentity box)
    {
        if (box == null)
        {
            Debug.LogError(
                "Cannot register a null box."
            );
            return false;
        }

        return Register(
            boxes,
            box.BoxId,
            box,
            "Box"
        );
    }

    public bool UnregisterBox(BoxIdentity box)
    {
        if (box == null ||
            string.IsNullOrWhiteSpace(box.BoxId))
        {
            return false;
        }

        return boxes.Remove(box.BoxId);
    }

    private static bool Register<T>(
        Dictionary<string, T> registry,
        string id,
        T component,
        string label
    ) where T : Component
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogError(
                $"{label} has an empty ID.",
                component
            );
            return false;
        }

        if (!registry.TryAdd(id, component))
        {
            Debug.LogError(
                $"Duplicate {label} ID: {id}",
                component
            );
            return false;
        }

        return true;
    }
}