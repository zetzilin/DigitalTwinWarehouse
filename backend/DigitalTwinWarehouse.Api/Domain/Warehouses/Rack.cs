namespace DigitalTwinWarehouse.Api.Domain.Warehouses;

public sealed class Rack
{
    public string RackId { get; set; } = string.Empty;

    public string GroupId { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }
}