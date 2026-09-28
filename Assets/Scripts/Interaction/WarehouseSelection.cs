using UnityEngine;

public enum WarehouseSelectionType
{
    None,
    Group,
    Rack,
    Slot,
    Box
}

public readonly struct WarehouseSelection
{
    public WarehouseSelectionType Type { get; }
    public string Id { get; }
    public Component Source { get; }

    public WarehouseSelection(
        WarehouseSelectionType type,
        string id,
        Component source
    )
    {
        Type = type;
        Id = id;
        Source = source;
    }

    public static WarehouseSelection None =>
        new WarehouseSelection(
            WarehouseSelectionType.None,
            string.Empty,
            null
        );
}