namespace DigitalTwinWarehouse.Api.Domain.Warehouses;

public sealed class Warehouse
{
    public string WarehouseId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string TimeZone { get; set; } = string.Empty;

    public WarehouseStatus Status { get; set; }

    public long StateVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}