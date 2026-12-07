using Tabsan.EduSphere.Application.Attendance;

namespace Tabsan.EduSphere.API.Services;

/// <summary>Every minute: tells parents about absences and late arrivals marked at least AbsenceAlerts:DelayMinutes ago.</summary>
public sealed class AbsenceAlertWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<AbsenceAlertWorker> _logger;

    public AbsenceAlertWorker(IServiceScopeFactory scopes, ILogger<AbsenceAlertWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the application finish starting (and migrations run) first.
        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var told = await scope.ServiceProvider.GetRequiredService<AbsenceAlertService>().NotifyDueAsync(DateTime.UtcNow, stoppingToken);
                if (told > 0) _logger.LogInformation("Absence alerts: {Count} student-day(s) told to families.", told);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogWarning(ex, "Absence alerts run failed."); }

            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
