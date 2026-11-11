namespace DigitalTwinWarehouse.Api.Domain.Accounts;

public sealed class WarehouseUser
{
    public string UserId { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public ICollection<WarehouseUserRole> Roles { get; set; } = [];
}

public sealed class WarehouseUserRole
{
    public string UserId { get; set; } = "";
    public string Role { get; set; } = "";
}

public static class WarehouseRoles
{
    public const string Employee = "Employee";
    public const string Admin = "Admin";
}
