namespace DigitalTwinWarehouse.Api.Domain.Warehouses;

public sealed class Box
{
    public string BoxId { get; set; } = string.Empty;

    public string WarehouseId { get; set; } = string.Empty;

    public string? CurrentSlotId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Category { get; set; } = "Uncategorized";

    public int Quantity { get; set; }

    public BoxStatus Status { get; set; }

    public long Version { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}