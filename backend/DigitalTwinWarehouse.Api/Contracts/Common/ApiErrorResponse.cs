using Microsoft.AspNetCore.Mvc;

namespace DigitalTwinWarehouse.Api.Contracts.Common;

public sealed class ApiErrorResponse : ProblemDetails
{
    public required string Code { get; init; }
}