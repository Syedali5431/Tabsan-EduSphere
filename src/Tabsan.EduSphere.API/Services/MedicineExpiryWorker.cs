using Tabsan.EduSphere.Application.Medical;

namespace Tabsan.EduSphere.API.Services;

/// <summary>Every hour: tells families when a medicine the school keeps for their child expires within 14 days (once per date).</summary>
public sealed class MedicineExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<MedicineExpiryWorker> _logger;

    public MedicineExpiryWorker(IServiceScopeFactory scopes, ILogger<MedicineExpiryWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var told = await scope.ServiceProvider.GetRequiredService<MedicalRecordService>().NotifyExpiringAsync(DateTime.UtcNow, stoppingToken);
                if (told > 0) _logger.LogInformation("Medicine expiry: {Count} family reminder(s) sent.", told);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogWarning(ex, "Medicine expiry run failed."); }

            try { await Task.Delay(TimeSpan.FromHours(1), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
