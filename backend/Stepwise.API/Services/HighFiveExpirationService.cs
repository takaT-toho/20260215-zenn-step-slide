using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;
using Stepwise.API.Hubs;

namespace Stepwise.API.Services;

public class HighFiveExpirationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<HighFiveExpirationService> _logger;
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(10);

    public HighFiveExpirationService(
        IServiceProvider serviceProvider,
        ILogger<HighFiveExpirationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("HighFiveExpirationService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpirePendingRequestsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in HighFiveExpirationService");
            }

            await Task.Delay(CheckInterval, stoppingToken);
        }

        _logger.LogInformation("HighFiveExpirationService stopped");
    }

    private async Task ExpirePendingRequestsAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StepwiseDbContext>();
        var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<InteractionHub>>();

        var now = DateTime.UtcNow;
        var expiredRequests = await context.HighFiveRequests
            .Where(r => r.Status == HighFiveRequestStatus.Pending && r.ExpiresAt < now)
            .ToListAsync(stoppingToken);

        if (expiredRequests.Count == 0) return;

        foreach (var request in expiredRequests)
        {
            request.Status = HighFiveRequestStatus.Expired;

            await hubContext.Clients.Group(request.SessionId.ToString())
                .SendAsync("HighFiveExpired", new
                {
                    requestId = request.Id,
                    userId = request.UserId,
                    clusterId = request.ClusterId,
                }, stoppingToken);
        }

        await context.SaveChangesAsync(stoppingToken);

        _logger.LogInformation("Expired {Count} high-five request(s)", expiredRequests.Count);
    }
}
