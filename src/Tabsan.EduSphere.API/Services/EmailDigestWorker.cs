using Tabsan.EduSphere.Application.Notifications;

namespace Tabsan.EduSphere.API.Services;

/// <summary>Plan M19.6: every 5 minutes, sends the email summaries that are due.</summary>
public sealed class EmailDigestWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<EmailDigestWorker> _logger;

    public EmailDigestWorker(IServiceScopeFactory scopes, ILogger<EmailDigestWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<EmailDigestService>().RunAsync(DateTime.UtcNow, stoppingToken);
                if (sent > 0) _logger.LogInformation("Email summaries: {Count} sent.", sent);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogWarning(ex, "Email summary run failed."); }

            try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
