using DigitalTwinWarehouse.Api.Domain.Operations;
using DigitalTwinWarehouse.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DigitalTwinWarehouse.Api.Services.Operations;

public sealed class ApprovedRequestWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ApprovedRequestWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Approved request worker started.");

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var db = scope.ServiceProvider
                        .GetRequiredService<WarehouseDbContext>();

                    var requestIds = await db.OperationRequests
                        .AsNoTracking()
                        .Where(request =>
                            request.WarehouseId == "WH-001" &&
                            request.Status == OperationRequestStatus.Approved)
                        .OrderBy(request => request.ReviewedAt)
                        .Select(request => request.RequestId)
                        .Take(20)
                        .ToListAsync(stoppingToken);

                    foreach (var requestId in requestIds)
                    {
                        try
                        {
                            using var applyScope = scopeFactory.CreateScope();
                            var applyService = applyScope.ServiceProvider
                                .GetRequiredService<OperationApplyService>();

                            var result = await applyService.ApplyAsync(
                                "WH-001",
                                requestId,
                                stoppingToken);

                            if (result.Request is not null)
                            {
                                logger.LogInformation(
                                    "Applied request {RequestId}.",
                                    requestId);
                            }
                            else if (result.Error is not null)
                            {
                                logger.LogWarning(
                                    "Could not apply request {RequestId}: {Code} - {Detail}",
                                    requestId,
                                    result.Error.Code,
                                    result.Error.Detail);
                            }
                            else
                            {
                                logger.LogError(
                                    "Apply service returned no result for {RequestId}.",
                                    requestId);
                            }
                        }
                        catch (OperationCanceledException)
                            when (stoppingToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(
                                ex,
                                "Error applying request {RequestId}.",
                                requestId);
                        }
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Failed to scan approved requests.");
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }
}