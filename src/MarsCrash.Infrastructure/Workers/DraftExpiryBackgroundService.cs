using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MarsCrash.Infrastructure.Workers;

public sealed class DraftExpiryBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<DraftExpiryBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            await ExpireStaleDraftsAsync(stoppingToken);
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ExpireStaleDraftsAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var reportRepo = scope.ServiceProvider.GetRequiredService<IRepository<CrashReport, Guid>>();
            var auditRepo = scope.ServiceProvider.GetRequiredService<IRepository<AuditLog, Guid>>();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var staleDrafts = await reportRepo.ListAsync(new ExpiringDraftsSpec(DateTimeOffset.UtcNow), ct);
            if (staleDrafts.Count == 0) return;

            foreach (var draft in staleDrafts)
            {
                draft.Expire();
                reportRepo.Update(draft);
                await auditRepo.AddAsync(new AuditLog(
                    Guid.NewGuid(), draft.Id, null, "DraftExpired",
                    $"{{\"marsId\":\"{draft.MarsId}\"}}"), ct);
            }

            await uow.SaveChangesAsync(ct);
            logger.LogInformation("Expired {Count} unsubmitted CR1 drafts past the 3-day window.", staleDrafts.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Error running 3-day draft expiry worker.");
        }
    }
}