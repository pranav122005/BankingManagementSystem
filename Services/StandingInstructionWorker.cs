using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BankingManagementSystem.Services;

public sealed class StandingInstructionWorker(IServiceScopeFactory scopeFactory, ILogger<StandingInstructionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var banking = scope.ServiceProvider.GetRequiredService<BankingService>();
                var count = await banking.ProcessDueStandingInstructionsAsync(stoppingToken);
                if (count > 0) logger.LogInformation("Executed {Count} standing instructions", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Standing instruction processing failed"); }
            try { await timer.WaitForNextTickAsync(stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
