using Microsoft.Extensions.Options;
using Tabsan.EduSphere.Application.Insights;

namespace Tabsan.EduSphere.API.Services;

/// <summary>
/// Every minute: sends the custom reports whose scheduled time has come. Every few hours (AtRisk:CheckEveryHours, 6 by default):
/// checks every course running now for students at risk and tells teachers about students who have become high risk.
/// </summary>
public sealed class InsightsWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IOptions<RiskModelOptions> _options;
    private readonly ILogger<InsightsWorker> _logger;

    public InsightsWorker(IServiceScopeFactory scopes, IOptions<RiskModelOptions> options, ILogger<InsightsWorker> logger)
    {
        _scopes = scopes;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the application finish starting (and migrations run) first.
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        var nextRiskCheck = DateTime.UtcNow;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<ReportBuilderService>().SendDueAsync(DateTime.UtcNow, stoppingToken);
                if (sent > 0) _logger.LogInformation("Report builder: {Count} scheduled report(s) sent.", sent);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogWarning(ex, "Scheduled reports run failed."); }

            if (_options.Value.Enabled && DateTime.UtcNow >= nextRiskCheck)
            {
                nextRiskCheck = DateTime.UtcNow.AddHours(Math.Max(1, _options.Value.CheckEveryHours));
                try
                {
                    using var scope = _scopes.CreateScope();
                    var told = await scope.ServiceProvider.GetRequiredService<AtRiskService>().CheckAllAsync(DateTime.UtcNow, stoppingToken);
                    if (told > 0) _logger.LogInformation("Students at risk: teachers told about {Count} newly high-risk student(s).", told);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { _logger.LogWarning(ex, "Students-at-risk check failed."); }
            }

            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
