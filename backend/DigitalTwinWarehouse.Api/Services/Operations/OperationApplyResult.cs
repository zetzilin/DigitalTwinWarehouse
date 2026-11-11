using DigitalTwinWarehouse.Api.Contracts.Operations;

namespace DigitalTwinWarehouse.Api.Services.Operations;

public sealed record OperationApplyError(
    int StatusCode,
    string Code,
    string Title,
    string Detail
);

public sealed record OperationApplyResult(
    OperationRequestResponse? Request,
    OperationApplyError? Error
)
{
    public static OperationApplyResult Success(OperationRequestResponse request)
        => new(request, null);

    public static OperationApplyResult Failure(
        int statusCode,
        string code,
        string title,
        string detail
    ) => new(null, new OperationApplyError(statusCode, code, title, detail));
}