using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;

namespace Stepwise.API.Services;

/// <summary>
/// Background service that automatically ends sessions after a period of inactivity.
/// </summary>
public class SessionTimeoutService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SessionTimeoutService> _logger;
    private readonly TimeSpan _checkInterval;
    private readonly TimeSpan _timeoutDuration;

    public SessionTimeoutService(
        IServiceProvider serviceProvider,
        ILogger<SessionTimeoutService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;

        // Default: check every 30 minutes, timeout after 6 hours
        var checkIntervalMinutes = configuration.GetValue<int>("SessionSettings:CheckIntervalMinutes", 30);
        var timeoutHours = configuration.GetValue<int>("SessionSettings:AutoTimeoutHours", 6);

        _checkInterval = TimeSpan.FromMinutes(checkIntervalMinutes);
        _timeoutDuration = TimeSpan.FromHours(timeoutHours);

        _logger.LogInformation(
            "SessionTimeoutService initialized: CheckInterval={CheckInterval}min, Timeout={Timeout}h",
            checkIntervalMinutes, timeoutHours);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SessionTimeoutService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndTimeoutSessionsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SessionTimeoutService");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        _logger.LogInformation("SessionTimeoutService stopped");
    }

    private async Task CheckAndTimeoutSessionsAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StepwiseDbContext>();

        var cutoffTime = DateTime.UtcNow - _timeoutDuration;

        var sessionsToEnd = await context.Sessions
            .Where(s => s.IsActive && s.LastActivityAt < cutoffTime)
            .ToListAsync(stoppingToken);

        if (sessionsToEnd.Count == 0)
        {
            _logger.LogDebug("No sessions to timeout");
            return;
        }

        foreach (var session in sessionsToEnd)
        {
            session.IsActive = false;
            session.EndedAt = DateTime.UtcNow;

            _logger.LogInformation(
                "Auto-ending session {SessionId} (Title: {Title}) due to inactivity. LastActivity: {LastActivity}",
                session.Id, session.Title, session.LastActivityAt);
        }

        await context.SaveChangesAsync(stoppingToken);

        _logger.LogInformation("Auto-ended {Count} inactive session(s)", sessionsToEnd.Count);
    }
}
