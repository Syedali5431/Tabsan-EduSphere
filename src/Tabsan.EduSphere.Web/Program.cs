using Tabsan.EduSphere.Web.Services;
using System.Security.Claims;
using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Tabsan.EduSphere.Application.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tabsan.EduSphere.Web.Localization;

var builder = WebApplication.CreateBuilder(args);

var env = builder.Environment;
builder.Configuration.AddEduSphereConfigurationHierarchy(env);
var environmentProfile = EnvironmentConfigurationResolver.Resolve(builder.Configuration, env);
var deploymentTopology = DeploymentTopologyResolver.Resolve(builder.Configuration, env);
var tenantIsolation = TenantIsolationResolver.Resolve(builder.Configuration, env, deploymentTopology);
StartupConfigurationFailSafeValidator.ValidateCommonStartupConfiguration(
    builder.Configuration,
    env,
    "Tabsan.EduSphere.Web",
    deploymentTopology,
    tenantIsolation);

var databaseConnection = DatabaseConnectionResolver.ResolveDefaultConnection(builder.Configuration, env);
var configurationSourceSummary = StartupVisibilityReporter.DescribeConfigurationSources(
    databaseConnection.Source,
    deploymentTopology.Source,
    tenantIsolation.Source);
var databaseType = StartupVisibilityReporter.DescribeDatabaseType(databaseConnection.ConnectionString);

Console.WriteLine($"[Web] Environment: {env.EnvironmentName} | App: {env.ApplicationName}");
Console.WriteLine($"[Web] Environment profile detection: {environmentProfile.EnvironmentName} via {environmentProfile.DetectionSource}");
foreach (var warning in environmentProfile.Warnings)
{
    Console.WriteLine($"[Web][Warning] {warning}");
}
Console.WriteLine($"[Web] Database type: {databaseType}");
Console.WriteLine($"[Web] Configuration source summary: {configurationSourceSummary}");
Console.WriteLine($"[Web] Deployment profile: Mode={deploymentTopology.Mode}, Customer={deploymentTopology.CustomerCode}, Domain={deploymentTopology.CustomerDomain}, Database={deploymentTopology.CustomerDatabaseName}, Scaling={deploymentTopology.ScalingEnabled} ({deploymentTopology.MinReplicas}-{deploymentTopology.MaxReplicas})");
Console.WriteLine($"[Web] Tenant isolation: Enabled={tenantIsolation.Enabled}, Mode={tenantIsolation.Mode}, Tenant={tenantIsolation.TenantCode}, Domain={tenantIsolation.TenantDomain}, Database={tenantIsolation.TenantDatabaseName}, Strategy={tenantIsolation.IsolationStrategy}");

// Final-Touches Phase 8 Stage 8.1 — auto-scaling policy metadata and startup guardrails.
var autoScalingEnabled = builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:Enabled", true);
var autoScalingMinReplicas = Math.Max(1, builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:MinReplicas", 2));
var autoScalingMaxReplicas = Math.Max(autoScalingMinReplicas, builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:MaxReplicas", 10));
if (autoScalingEnabled && autoScalingMinReplicas > autoScalingMaxReplicas)
{
    throw new InvalidOperationException("InfrastructureTuning:AutoScaling min replicas cannot exceed max replicas.");
}
Console.WriteLine($"[Web] Infrastructure auto-scaling policy: Enabled={autoScalingEnabled}, MinReplicas={autoScalingMinReplicas}, MaxReplicas={autoScalingMaxReplicas}");

// Final-Touches Phase 8 Stage 8.2 — host limits tuning for high-concurrency request handling.
var hostMinWorkerThreads = Math.Max(Environment.ProcessorCount * 8, builder.Configuration.GetValue("InfrastructureTuning:HostLimits:ThreadPoolMinWorkerThreads", Environment.ProcessorCount * 12));
var hostMinCompletionPortThreads = Math.Max(Environment.ProcessorCount * 8, builder.Configuration.GetValue("InfrastructureTuning:HostLimits:ThreadPoolMinCompletionPortThreads", Environment.ProcessorCount * 12));
var hostMaxConcurrentConnections = builder.Configuration.GetValue<long?>("InfrastructureTuning:HostLimits:MaxConcurrentConnections");
var hostMaxConcurrentUpgradedConnections = builder.Configuration.GetValue<long?>("InfrastructureTuning:HostLimits:MaxConcurrentUpgradedConnections");
ThreadPool.GetMinThreads(out var currentMinWorkerThreads, out var currentMinCompletionPortThreads);
if (hostMinWorkerThreads > currentMinWorkerThreads || hostMinCompletionPortThreads > currentMinCompletionPortThreads)
{
    var targetMinWorkerThreads = Math.Max(currentMinWorkerThreads, hostMinWorkerThreads);
    var targetMinCompletionPortThreads = Math.Max(currentMinCompletionPortThreads, hostMinCompletionPortThreads);
    ThreadPool.SetMinThreads(targetMinWorkerThreads, targetMinCompletionPortThreads);
    Console.WriteLine($"[Web] ThreadPool min threads tuned: Worker={targetMinWorkerThreads}, IO={targetMinCompletionPortThreads}");
}

// Final-Touches Phase 8 Stage 8.3 — network stack tuning for high connection volume and outbound saturation control.
var networkKeepAliveTimeoutSeconds = Math.Max(30, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:KeepAliveTimeoutSeconds", 120));
var networkRequestHeadersTimeoutSeconds = Math.Max(5, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:RequestHeadersTimeoutSeconds", 20));
var networkHttp2KeepAlivePingDelaySeconds = Math.Max(5, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:Http2KeepAlivePingDelaySeconds", 30));
var networkHttp2KeepAlivePingTimeoutSeconds = Math.Max(5, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:Http2KeepAlivePingTimeoutSeconds", 10));
var networkHttp2MaxStreamsPerConnection = Math.Max(100, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:Http2MaxStreamsPerConnection", 200));
var networkOutboundMaxConnectionsPerServer = Math.Max(25, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:OutboundMaxConnectionsPerServer", 256));
var networkOutboundConnectTimeoutSeconds = Math.Max(2, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:OutboundConnectTimeoutSeconds", 10));

var eduApiBaseUrl = builder.Configuration["EduApi:BaseUrl"];
if (environmentProfile.ShouldPreferProfile && !string.IsNullOrWhiteSpace(environmentProfile.AppConnectionString))
{
    eduApiBaseUrl = environmentProfile.AppConnectionString;
}
else if (string.IsNullOrWhiteSpace(eduApiBaseUrl) && !string.IsNullOrWhiteSpace(environmentProfile.AppConnectionString))
{
    eduApiBaseUrl = environmentProfile.AppConnectionString;
}
if (string.IsNullOrWhiteSpace(eduApiBaseUrl))
{
    throw new InvalidOperationException("EduApi:BaseUrl is required for Tabsan.EduSphere.Web startup.");
}
StartupConfigurationFailSafeValidator.ValidateRequiredSetting(builder.Environment, "Tabsan.EduSphere.Web", "EduApi:BaseUrl", eduApiBaseUrl);
// The sign-in page, the API client and the other readers take EduApi:BaseUrl from configuration, so publish the resolved
// address there; before, EDUSPHERE_APP_BASE_URL or an environment profile only passed this check and the portal kept
// calling the API named in appsettings (a second installation on other ports used the first one's API).
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["EduApi:BaseUrl"] = eduApiBaseUrl });
Console.WriteLine($"[Web] API address (EduApi:BaseUrl): {eduApiBaseUrl}");
var useForwardedHeaders = builder.Configuration.GetValue<bool>("ReverseProxy:Enabled");
var configuredKnownProxies = builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [];
// Final-Touches Phase 34 Stage 4.2 — edge/static caching controls for CDN-friendly web assets.
var staticAssetCachingEnabled = builder.Configuration.GetValue("StaticAssetCaching:Enabled", true);
var staticAssetMaxAgeSeconds = Math.Max(0, builder.Configuration.GetValue("StaticAssetCaching:MaxAgeSeconds", 86400));

// Add services to the container.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});
// Final-Touches Phase 8 Stage 8.3 — stabilize outbound HTTP under high parallel fan-out.
builder.Services.ConfigureHttpClientDefaults(httpClientBuilder =>
{
    httpClientBuilder.ConfigurePrimaryHttpMessageHandler(() => new System.Net.Http.SocketsHttpHandler
    {
        MaxConnectionsPerServer = networkOutboundMaxConnectionsPerServer,
        EnableMultipleHttp2Connections = true,
        PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
        PooledConnectionLifetime = TimeSpan.FromMinutes(10),
        ConnectTimeout = TimeSpan.FromSeconds(networkOutboundConnectTimeoutSeconds)
    });
});
// Final-Touches Phase 34 Stage 2.3 — require shared data-protection keys in production so auth cookies work across web nodes.
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("Tabsan.EduSphere.Web");
var sharedKeyRingPath = builder.Configuration["ScaleOut:SharedDataProtectionKeyRingPath"];
if (!string.IsNullOrWhiteSpace(sharedKeyRingPath))
{
    Directory.CreateDirectory(sharedKeyRingPath);
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(sharedKeyRingPath));
}
else if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
{
    throw new InvalidOperationException("ScaleOut:SharedDataProtectionKeyRingPath is required outside Development/Testing to keep web auth cookies valid across instances.");
}

StartupConfigurationFailSafeValidator.ValidateRequiredSetting(builder.Environment, "Tabsan.EduSphere.Web", "ScaleOut:SharedDataProtectionKeyRingPath", sharedKeyRingPath);

// Final-Touches Phase 34 Stage 3.3 — transport tuning for keep-alive and HTTP/2-friendly connection handling.
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(networkKeepAliveTimeoutSeconds);
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(networkRequestHeadersTimeoutSeconds);
    options.Limits.Http2.KeepAlivePingDelay = TimeSpan.FromSeconds(networkHttp2KeepAlivePingDelaySeconds);
    options.Limits.Http2.KeepAlivePingTimeout = TimeSpan.FromSeconds(networkHttp2KeepAlivePingTimeoutSeconds);
    options.Limits.Http2.MaxStreamsPerConnection = networkHttp2MaxStreamsPerConnection;
    if (hostMaxConcurrentConnections is > 0)
    {
        options.Limits.MaxConcurrentConnections = hostMaxConcurrentConnections;
    }

    if (hostMaxConcurrentUpgradedConnections is > 0)
    {
        options.Limits.MaxConcurrentUpgradedConnections = hostMaxConcurrentUpgradedConnections;
    }
});

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".Tabsan.EduSphere.Web.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient("EduApi");
// Plan M13 — SCORM package uploads can be large (Scorm:MaxPackageMb on the API).
builder.Services.AddHttpClient(Tabsan.EduSphere.Web.Services.EduApiClient.ScormUploadClient, c => c.Timeout = TimeSpan.FromMinutes(30));
// Plan M11 — portal languages (English, Urdu, Arabic): translations keyed by the English text.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<Tabsan.EduSphere.Web.Services.LicenseNoticeClient>();
builder.Services.AddSingleton<TranslationStore>();
builder.Services.AddSingleton<IPortalText, PortalText>();
// Urdu and Arabic text is written as text, not as &#x…; entities (Razor's default encoder only passes Basic Latin).
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));
// Flash messages (TempData) are English keys translated where pages show them (@T.Text), in the language of that page.
builder.Services.AddScoped<IEduApiClient, EduApiClient>();

if (useForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
        options.RequireHeaderSymmetry = builder.Configuration.GetValue("ReverseProxy:RequireHeaderSymmetry", true);
        options.ForwardLimit = builder.Configuration.GetValue<int?>("ReverseProxy:ForwardLimit") ?? 2;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();

        foreach (var proxyIp in configuredKnownProxies)
        {
            if (IPAddress.TryParse(proxyIp, out var parsedIp))
            {
                options.KnownProxies.Add(parsedIp);
            }
        }
    });
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (useForwardedHeaders)
{
    app.UseForwardedHeaders();
}

if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}
app.UseResponseCompression();
// Final-Touches Phase 34 Stage 4.2 — apply cache headers only to static files, not authenticated/dynamic MVC responses.
// The Android app can be offered for download from wwwroot/app (not a type ASP.NET knows by default).
var staticContentTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
staticContentTypes.Mappings[".apk"] = "application/vnd.android.package-archive";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = staticContentTypes,
    OnPrepareResponse = context =>
    {
        // Plan M4.2 — the service worker must always be revalidated, or users keep an old version for days.
        if (string.Equals(context.Context.Request.Path.Value, "/sw.js", StringComparison.OrdinalIgnoreCase))
        {
            context.Context.Response.Headers["Cache-Control"] = "no-cache";
            context.Context.Response.Headers["Service-Worker-Allowed"] = "/";
            return;
        }

        if (!staticAssetCachingEnabled)
        {
            return;
        }

        context.Context.Response.Headers["Cache-Control"] = $"public,max-age={staticAssetMaxAgeSeconds}";
    }
});

// Session must be available before routing / auth so IEduApiClient can read login tokens.
app.UseSession();

app.UseRouting();

app.UseAuthentication();

// Build a request principal from protected cookie identity so User.IsInRole works across stateless web nodes.
app.Use(async (context, next) =>
{
    var api = context.RequestServices.GetRequiredService<IEduApiClient>();
    var identity = api.GetSessionIdentity();

    if (identity is not null)
    {
        try
        {
            var claims = new List<Claim>();

            // The user id: pages compare it with owners (own tickets, own replies). Without it they always saw "someone else".
            if (identity.UserId is { } userId)
            {
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
            }

            if (!string.IsNullOrWhiteSpace(identity.UserName))
            {
                claims.Add(new Claim(ClaimTypes.Name, identity.UserName));
            }

            if (!string.IsNullOrWhiteSpace(identity.Email))
            {
                claims.Add(new Claim(ClaimTypes.Email, identity.Email));
            }

            foreach (var role in identity.Roles)
            {
                if (string.IsNullOrWhiteSpace(role))
                    continue;

                claims.Add(new Claim(ClaimTypes.Role, role));
                claims.Add(new Claim("role", role));
            }

            if (claims.Count > 0)
            {
                var principalIdentity = new ClaimsIdentity(claims, authenticationType: "SessionJwt");
                context.User = new ClaimsPrincipal(principalIdentity);
            }
        }
        catch
        {
            // Ignore malformed identity cookies and continue without overriding principal.
        }
    }

    await next();
});

// Plan M11 — the request language: ?lang= → the user's saved choice → cookie → institution default → browser (when allowed).
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(PortalCultures.English),
    SupportedCultures = PortalCultures.All,
    SupportedUICultures = PortalCultures.All,
    FallBackToParentCultures = false,
    FallBackToParentUICultures = false,
    RequestCultureProviders = [new PortalRequestCultureProvider()]
});

// The API's per-minute limit reached: a "please wait" answer (429), not the error page.
app.UseApiRateLimitedResponse();

app.UseAuthorization();
// UseSession was moved before UseRouting above — session data must be available during auth.

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
