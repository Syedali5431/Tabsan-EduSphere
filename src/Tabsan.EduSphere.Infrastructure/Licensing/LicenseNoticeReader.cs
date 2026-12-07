using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Licensing;

namespace Tabsan.EduSphere.Infrastructure.Licensing;

/// <summary>
/// The licence as people are told about it when they connect or sign in. The expiry is compared with the clock every time; the
/// signed file itself is verified again at least every five minutes (<see cref="LicenseStatusCache"/>), by one request at a time.
/// </summary>
public sealed class LicenseNoticeReader(LicenseStatusCache cache, IServiceScopeFactory scopes, IConfiguration configuration, IHostEnvironment env,
    ILogger<LicenseNoticeReader> logger) : ILicenseNotice
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <summary>As LicenseReadOnlyMiddleware: whether saving is refused without a valid licence.</summary>
    private readonly bool _enforced = configuration.GetValue("Licensing:EnforceReadOnlyWhenUnlicensed", true) && !env.IsEnvironment("Testing");

    public async Task<LicenseNotice> CurrentAsync(string? host, CancellationToken ct = default)
    {
        var status = cache.TryGet() ?? await VerifyAsync(ct);
        if (status == LicenseStatus.Active && !IsFor(host)) status = LicenseStatus.Invalid;
        return LicenseNotice.Of(cache.IsMissing ? LicenseNotice.Missing : status switch
        {
            LicenseStatus.Active => LicenseNotice.Active,
            LicenseStatus.Expired => LicenseNotice.Expired,
            _ => LicenseNotice.Invalid
        }, _enforced);
    }

    private async Task<LicenseStatus> VerifyAsync(CancellationToken ct)
    {
        await _oneAtATime.WaitAsync(ct);
        try
        {
            if (cache.TryGet() is { } fresh) return fresh;
            using var scope = scopes.CreateScope();
            var status = await scope.ServiceProvider.GetRequiredService<LicenseValidationService>().ValidateCurrentAsync(ct);
            return cache.TryGet() ?? status;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Another request or the daily check saved the licence row at the same moment, or the database did not answer:
            // nobody is told that the licence is wrong because of that.
            logger.LogWarning(ex, "The licence could not be verified just now.");
            return cache.TryGet() ?? cache.Last ?? LicenseStatus.Active;
        }
        finally { _oneAtATime.Release(); }
    }

    /// <summary>As LicenseDomainMiddleware: the address it was activated at (any local address while developing).</summary>
    private bool IsFor(string? host)
        => cache.Domain is not { Length: > 0 } domain || string.IsNullOrEmpty(host) || string.Equals(domain, host, StringComparison.OrdinalIgnoreCase)
           || (env.IsDevelopment() && host is "localhost" or "127.0.0.1");
}
