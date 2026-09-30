namespace DigitalTwinWarehouse.Api.Domain.Warehouses;

public sealed class WarehouseGroup
{
    public string GroupId { get; set; } = string.Empty;

    public string WarehouseId { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }
}