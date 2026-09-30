namespace DigitalTwinWarehouse.Api.Domain.Warehouses;

public sealed class Slot
{
    public string SlotId { get; set; } = string.Empty;

    public string RackId { get; set; } = string.Empty;

    public int LevelNumber { get; set; }

    public int PositionNumber { get; set; }

    public SlotStatus Status { get; set; } = SlotStatus.Active;
}