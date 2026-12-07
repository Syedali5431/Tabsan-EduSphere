// ── Builder configuration ──────────────────────────────────────────────────────

using System.Net;
using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.DataProtection;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Modules;
using Tabsan.EduSphere.Application.Academic;
using Tabsan.EduSphere.Application.Assignments;
using Tabsan.EduSphere.Application.Attendance;
using Tabsan.EduSphere.Application.Fyp;
using Tabsan.EduSphere.Application.Notifications;
using Tabsan.EduSphere.Application.Quizzes;
using Tabsan.EduSphere.Application.AiChat;
using Tabsan.EduSphere.API.Middleware;
using Tabsan.EduSphere.Infrastructure.AiChat;
using Tabsan.EduSphere.Infrastructure.Analytics;
using Tabsan.EduSphere.BackgroundJobs;
using Tabsan.EduSphere.Infrastructure.Auditing;
using Tabsan.EduSphere.Infrastructure.Auth;
using Tabsan.EduSphere.Infrastructure.Licensing;
using Tabsan.EduSphere.Infrastructure.Modules;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.Infrastructure.Repositories;
using Tabsan.EduSphere.Application.Services;
using Tabsan.EduSphere.Infrastructure.Exporters;
using Tabsan.EduSphere.Infrastructure.Integrations;
using Tabsan.EduSphere.API.Authorization;
using Tabsan.EduSphere.API.Services;
using Tabsan.EduSphere.API.Services.TwoFactor;
using Tabsan.EduSphere.API.Services.Setup;
using Tabsan.EduSphere.Application.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using Serilog;
using Serilog.Events;
using OpenTelemetry.Metrics;

static string RequireSecureStartupValue(IConfiguration configuration, IHostEnvironment environment, string settingPath, int minLength = 1)
    => SecureConfigurationValidator.RequireSecureValue(configuration, environment, settingPath, minLength);

var builder = WebApplication.CreateBuilder(args);

var env = builder.Environment;
builder.Configuration.AddEduSphereConfigurationHierarchy(env);
var environmentProfile = EnvironmentConfigurationResolver.Resolve(builder.Configuration, env);
var deploymentTopology = DeploymentTopologyResolver.Resolve(builder.Configuration, env);
var tenantIsolation = TenantIsolationResolver.Resolve(builder.Configuration, env, deploymentTopology);

Console.WriteLine($"[Startup] Environment: {env.EnvironmentName} | App: {env.ApplicationName}");
Console.WriteLine("[Startup] Configuration sources: appsettings.json, appsettings.{Environment}.json, environment variables");
Console.WriteLine($"[Startup] Environment profile detection: {environmentProfile.EnvironmentName} via {environmentProfile.DetectionSource}");
foreach (var warning in environmentProfile.Warnings)
{
    Console.WriteLine($"[Startup][Warning] {warning}");
}

// Final-Touches Phase 34 Stage 2.1 — per-instance identity baseline for horizontal API scale verification.
var configuredInstanceId = builder.Configuration["ScaleOut:InstanceId"];
var runtimeInstanceId = string.IsNullOrWhiteSpace(configuredInstanceId)
    ? $"{Environment.MachineName.ToLowerInvariant()}-p{Environment.ProcessId}"
    : configuredInstanceId.Trim();
var exposeInstanceHeader = builder.Configuration.GetValue("ScaleOut:ExposeInstanceHeader", true);
var processStartUtc = DateTimeOffset.UtcNow;
Console.WriteLine($"[Startup] ScaleOut InstanceId: {runtimeInstanceId} | ExposeInstanceHeader: {exposeInstanceHeader}");

// Final-Touches Phase 9 Stage 9.1 — shared observability state for Prometheus metrics and latency SLO snapshots.
builder.Services.AddSingleton(new ObservabilityMetrics(processStartUtc));
builder.Services.Configure<BackgroundJobReliabilityOptions>(builder.Configuration.GetSection(BackgroundJobReliabilityOptions.SectionName));
builder.Services.Configure<NotificationEmailOptions>(builder.Configuration.GetSection(NotificationEmailOptions.SectionName));
builder.Services.Configure<NotificationSmsOptions>(builder.Configuration.GetSection(NotificationSmsOptions.SectionName));
builder.Services.AddSingleton<BackgroundJobHealthTracker>();

// Final-Touches Phase 8 Stage 8.1 — auto-scaling policy metadata and startup guardrails.
var autoScalingEnabled = builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:Enabled", true);
var autoScalingMinReplicas = Math.Max(1, builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:MinReplicas", 2));
var autoScalingMaxReplicas = Math.Max(autoScalingMinReplicas, builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:MaxReplicas", 12));
var autoScalingTargetCpuPercent = Math.Clamp(builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:TargetCpuUtilizationPercent", 70), 30, 95);
var autoScalingTargetMemoryPercent = Math.Clamp(builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:TargetMemoryUtilizationPercent", 75), 30, 95);
var autoScalingScaleOutCooldownSeconds = Math.Max(15, builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:ScaleOutCooldownSeconds", 60));
var autoScalingScaleInCooldownSeconds = Math.Max(30, builder.Configuration.GetValue("InfrastructureTuning:AutoScaling:ScaleInCooldownSeconds", 180));
if (autoScalingEnabled && autoScalingMinReplicas > autoScalingMaxReplicas)
{
    throw new InvalidOperationException("InfrastructureTuning:AutoScaling min replicas cannot exceed max replicas.");
}
Console.WriteLine($"[Startup] Infrastructure auto-scaling policy: Enabled={autoScalingEnabled}, MinReplicas={autoScalingMinReplicas}, MaxReplicas={autoScalingMaxReplicas}, CpuTarget={autoScalingTargetCpuPercent}%, MemoryTarget={autoScalingTargetMemoryPercent}%");

// Final-Touches Phase 8 Stage 8.2 — host limits tuning for high-concurrency request handling.
var hostMinWorkerThreads = Math.Max(Environment.ProcessorCount * 8, builder.Configuration.GetValue("InfrastructureTuning:HostLimits:ThreadPoolMinWorkerThreads", Environment.ProcessorCount * 16));
var hostMinCompletionPortThreads = Math.Max(Environment.ProcessorCount * 8, builder.Configuration.GetValue("InfrastructureTuning:HostLimits:ThreadPoolMinCompletionPortThreads", Environment.ProcessorCount * 16));
var hostMaxConcurrentConnections = builder.Configuration.GetValue<long?>("InfrastructureTuning:HostLimits:MaxConcurrentConnections");
var hostMaxConcurrentUpgradedConnections = builder.Configuration.GetValue<long?>("InfrastructureTuning:HostLimits:MaxConcurrentUpgradedConnections");
ThreadPool.GetMinThreads(out var currentMinWorkerThreads, out var currentMinCompletionPortThreads);
if (hostMinWorkerThreads > currentMinWorkerThreads || hostMinCompletionPortThreads > currentMinCompletionPortThreads)
{
    var targetMinWorkerThreads = Math.Max(currentMinWorkerThreads, hostMinWorkerThreads);
    var targetMinCompletionPortThreads = Math.Max(currentMinCompletionPortThreads, hostMinCompletionPortThreads);
    ThreadPool.SetMinThreads(targetMinWorkerThreads, targetMinCompletionPortThreads);
    Console.WriteLine($"[Startup] ThreadPool min threads tuned: Worker={targetMinWorkerThreads}, IO={targetMinCompletionPortThreads}");
}

// Final-Touches Phase 8 Stage 8.3 — network stack tuning for high connection volume and outbound saturation control.
var networkKeepAliveTimeoutSeconds = Math.Max(30, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:KeepAliveTimeoutSeconds", 120));
var networkRequestHeadersTimeoutSeconds = Math.Max(5, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:RequestHeadersTimeoutSeconds", 20));
var networkHttp2KeepAlivePingDelaySeconds = Math.Max(5, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:Http2KeepAlivePingDelaySeconds", 30));
var networkHttp2KeepAlivePingTimeoutSeconds = Math.Max(5, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:Http2KeepAlivePingTimeoutSeconds", 10));
var networkHttp2MaxStreamsPerConnection = Math.Max(100, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:Http2MaxStreamsPerConnection", 200));
var networkOutboundMaxConnectionsPerServer = Math.Max(50, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:OutboundMaxConnectionsPerServer", 512));
var networkOutboundConnectTimeoutSeconds = Math.Max(2, builder.Configuration.GetValue("InfrastructureTuning:NetworkStack:OutboundConnectTimeoutSeconds", 10));

var databaseConnection = DatabaseConnectionResolver.ResolveDefaultConnection(builder.Configuration, env);
var configuredConnectionString = databaseConnection.ConnectionString;
var runtimeSetup = DatabaseSetupBootstrapper.Resolve(builder.Environment.ContentRootPath, configuredConnectionString);
var activeDatabaseProvider = runtimeSetup.Provider;
configuredConnectionString = runtimeSetup.ConnectionString;
StartupConfigurationFailSafeValidator.ValidateCommonStartupConfiguration(
    builder.Configuration,
    env,
    "Tabsan.EduSphere.API",
    databaseConnection,
    deploymentTopology,
    tenantIsolation);

var configurationSourceSummary = StartupVisibilityReporter.DescribeConfigurationSources(
    databaseConnection.Source,
    deploymentTopology.Source,
    tenantIsolation.Source);
var databaseType = StartupVisibilityReporter.DescribeDatabaseType(configuredConnectionString);

var useForwardedHeaders = builder.Configuration.GetValue<bool>("ReverseProxy:Enabled");
var configuredKnownProxies = builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [];

Console.WriteLine($"[Startup] Database type: {databaseType}");
Console.WriteLine($"[Startup] Configuration source summary: {configurationSourceSummary}");
Console.WriteLine($"[Startup] Database connection source: {databaseConnection.Source}");
Console.WriteLine($"[Startup] Runtime database setup source: {runtimeSetup.Source}");
Console.WriteLine($"[Startup] Deployment profile: Mode={deploymentTopology.Mode}, Customer={deploymentTopology.CustomerCode}, Domain={deploymentTopology.CustomerDomain}, Database={deploymentTopology.CustomerDatabaseName}, Scaling={deploymentTopology.ScalingEnabled} ({deploymentTopology.MinReplicas}-{deploymentTopology.MaxReplicas})");
Console.WriteLine($"[Startup] Tenant isolation: Enabled={tenantIsolation.Enabled}, Mode={tenantIsolation.Mode}, Tenant={tenantIsolation.TenantCode}, Domain={tenantIsolation.TenantDomain}, Database={tenantIsolation.TenantDatabaseName}, Strategy={tenantIsolation.IsolationStrategy}");

var databaseSetupState = new DatabaseSetupRuntimeState();
databaseSetupState.Set(activeDatabaseProvider, configuredConnectionString, requiresSetup: false, lastError: null);
builder.Services.AddSingleton(databaseSetupState);
builder.Services.AddSingleton<IDatabaseSetupService, DatabaseSetupService>();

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

// Final-Touches Phase 9 Stage 9.1 — publish OpenTelemetry metrics with Prometheus scraping support.
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics.AddAspNetCoreInstrumentation();
        metrics.AddHttpClientInstrumentation();
        metrics.AddRuntimeInstrumentation();
        metrics.AddProcessInstrumentation();
        metrics.AddMeter(ObservabilityMetrics.MeterName);
        metrics.AddPrometheusExporter();
    });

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

// ── Serilog (structured logging — console + rolling file) ───────────────────────
builder.Host.UseSerilog((ctx, services, config) =>
{
    var isDev = ctx.HostingEnvironment.IsDevelopment();
    var minLevel = isDev ? LogEventLevel.Debug : LogEventLevel.Warning;

    config
        .MinimumLevel.Is(minLevel)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "Tabsan.EduSphere.API")
        .WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
        .WriteTo.File(
            path: "logs/app-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
});

// ── Database ────────────────────────────────────────────────────────────────────
// Reads the connection string from appsettings.json → ConnectionStrings:DefaultConnection.
builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, opts) =>
{
    var setupState = serviceProvider.GetRequiredService<DatabaseSetupRuntimeState>().Snapshot();
    if (setupState.Provider == RuntimeDatabaseProvider.Sqlite)
    {
        opts.UseSqlite(setupState.ConnectionString,
            sql => sql.MigrationsAssembly("Tabsan.EduSphere.Infrastructure"));
    }
    else
    {
        opts.UseSqlServer(setupState.ConnectionString,
            sql =>
            {
                sql.MigrationsAssembly("Tabsan.EduSphere.Infrastructure");
                sql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(30), null);
            });
    }
});

// ── JWT Authentication ──────────────────────────────────────────────────────────
// Binds JwtSettings section from appsettings.json so options are strongly-typed.
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<AuthSecurityOptions>(builder.Configuration.GetSection(AuthSecurityOptions.SectionName));
// Demo installations only: one shared sign-in that opens the chosen role's account (off unless DemoLogin:Enabled).
builder.Services.Configure<Tabsan.EduSphere.Application.Auth.DemoLoginOptions>(
    builder.Configuration.GetSection(Tabsan.EduSphere.Application.Auth.DemoLoginOptions.SectionName));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()!;
var authSecuritySettings = builder.Configuration.GetSection(AuthSecurityOptions.SectionName).Get<AuthSecurityOptions>() ?? new AuthSecurityOptions();

// Final-Touches Phase 34 Stage 34.1 - block unsafe MFA bootstrap in non-dev/test environments.
if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
{
    if (authSecuritySettings.Mfa.Enabled)
    {
        if (string.IsNullOrWhiteSpace(authSecuritySettings.Mfa.TotpIssuer))
        {
            throw new InvalidOperationException("AuthSecurity:Mfa is enabled but AuthSecurity:Mfa:TotpIssuer is not configured.");
        }

        if (authSecuritySettings.Mfa.RequireForPrivilegedRolesOnly
            && (authSecuritySettings.Mfa.PrivilegedRoles is null || authSecuritySettings.Mfa.PrivilegedRoles.Length == 0))
        {
            throw new InvalidOperationException("AuthSecurity:Mfa:RequireForPrivilegedRolesOnly is enabled but no privileged roles are configured.");
        }
    }

    RequireSecureStartupValue(builder.Configuration, builder.Environment, "JwtSettings:SecretKey", minLength: 32);

    var notificationEmailEnabled = builder.Configuration.GetValue("NotificationEmail:Enabled", false);
    if (notificationEmailEnabled)
    {
        RequireSecureStartupValue(builder.Configuration, builder.Environment, "Email:Username");
        RequireSecureStartupValue(builder.Configuration, builder.Environment, "Email:Password");
    }

    RequireSecureStartupValue(builder.Configuration, builder.Environment, "ScaleOut:RedisConnectionString");
    RequireSecureStartupValue(builder.Configuration, builder.Environment, "MediaStorage:SignedUrlSecret");

    var queueProvider = builder.Configuration["QueuePlatform:Provider"]?.Trim() ?? "InMemory";
    var rabbitMqEnabled = builder.Configuration.GetValue("QueuePlatform:RabbitMq:Enabled", false)
        || string.Equals(queueProvider, "RabbitMq", StringComparison.OrdinalIgnoreCase);
    if (rabbitMqEnabled)
    {
        RequireSecureStartupValue(builder.Configuration, builder.Environment, "QueuePlatform:RabbitMq:ConnectionString");
    }
}

// Plan M14.3 — "Bearer esk_…" is a personal access token (integrations); any other bearer value is a sign-in JWT.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "BearerOrApiToken";
        options.DefaultChallengeScheme = "BearerOrApiToken";
    })
    .AddPolicyScheme("BearerOrApiToken", "Sign-in JWT or API token", options =>
        options.ForwardDefaultSelector = context =>
            context.Request.Headers.Authorization.ToString().StartsWith("Bearer " + Tabsan.EduSphere.Domain.Identity.ApiToken.Prefix, StringComparison.Ordinal)
                ? Tabsan.EduSphere.API.Services.ApiTokenAuthenticationHandler.SchemeName
                : JwtBearerDefaults.AuthenticationScheme)
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, Tabsan.EduSphere.API.Services.ApiTokenAuthenticationHandler>(
        Tabsan.EduSphere.API.Services.ApiTokenAuthenticationHandler.SchemeName, _ => { })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtSettings.Issuer,
            ValidAudience            = jwtSettings.Audience,
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            ClockSkew = TimeSpan.Zero // no extra leeway on token expiry
        };
    });

// ── Authorization policies ──────────────────────────────────────────────────────
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("SuperAdmin", p => p.RequireRole("SuperAdmin"));
    opts.AddPolicy("Admin",      p => p.RequireRole("SuperAdmin", "Admin"));
    opts.AddPolicy("Finance",    p => p.RequireRole("SuperAdmin", "Finance"));
    opts.AddPolicy("Faculty",    p => p.RequireRole("SuperAdmin", "Admin", "Faculty"));
    opts.AddPolicy("Student",    p => p.RequireRole("SuperAdmin", "Admin", "Faculty", "Student"));
});

builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

// ── Infrastructure services ─────────────────────────────────────────────────────
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ILicenseRepository, LicenseRepository>();
builder.Services.AddScoped<IModuleRepository, ModuleRepository>();
builder.Services.AddScoped<IUserSessionRepository, UserSessionRepository>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantScopeResolver, HttpTenantScopeResolver>();
builder.Services.AddScoped<IAccessScopeResolver, HttpAccessScopeResolver>();

// ── RBAC Permission Service ─────────────────────────────────────────────────
builder.Services.AddScoped<IRoleResourcePermissionRepository, RoleResourcePermissionRepository>();
builder.Services.AddSingleton<IPermissionService, PermissionService>();

builder.Services.AddScoped<ITokenService, TokenService>();
// Plan M14.3 — personal access tokens for the public REST API.
builder.Services.Configure<Tabsan.EduSphere.Application.Auth.ApiTokenOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Auth.ApiTokenOptions.SectionName));
builder.Services.AddScoped<Tabsan.EduSphere.Application.Auth.IApiTokenRepository, Tabsan.EduSphere.Infrastructure.Repositories.ApiTokenRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Auth.ApiTokenService>();
builder.Services.AddScoped<TokenService>(); // also registered directly for AuthController resolving
builder.Services.AddScoped<IPasswordHasher, Argon2idPasswordHasher>();
builder.Services.AddScoped<ITotpService, TotpService>();
builder.Services.AddDataProtection().SetApplicationName("Tabsan.EduSphere.API");
builder.Services.AddScoped<ITwoFactorStateStore, TwoFactorStateStore>();
// Plan M1 Stage M1.2 — OpenID Connect single sign-on.
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Interfaces.IOidcClient, Tabsan.EduSphere.Infrastructure.Auth.OidcClient>(client => client.Timeout = TimeSpan.FromSeconds(15));
// Plan M1 Stage M1.3 — SAML 2.0 (IdP metadata fetched over this client). The SP certificate signs AuthnRequests and
// decrypts encrypted assertions when a provider asks for it.
builder.Services.AddSingleton(sp => new Tabsan.EduSphere.Infrastructure.Auth.SamlServiceProviderCertificate(
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<Tabsan.EduSphere.Application.Auth.AuthSecurityOptions>>().Value.Sso.SpCertificateFile,
    sp.GetService<ILogger<Tabsan.EduSphere.Infrastructure.Auth.SamlServiceProviderCertificate>>()));
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Interfaces.ISamlClient, Tabsan.EduSphere.Infrastructure.Auth.SamlClient>(client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISsoRepository, Tabsan.EduSphere.Infrastructure.Repositories.SsoRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISsoSignInService, Tabsan.EduSphere.Application.Auth.SsoSignInService>();
// Plan M1 Stage M1.4 — SSO-only enforcement for password login, linked-account management.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISsoLoginPolicy, Tabsan.EduSphere.Application.Auth.SsoLoginPolicy>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISsoAccountService, Tabsan.EduSphere.Application.Auth.SsoAccountService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISsoSettingsService, Tabsan.EduSphere.Application.Auth.SsoSettingsService>(); // Plan M1.5
builder.Services.AddScoped<TwoFactorService>();
builder.Services.AddScoped<QRCodeService>();
builder.Services.AddScoped<TwoFactorSetupService>();
builder.Services.AddScoped<LicenseValidationService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Infrastructure.Licensing.LicenseStatusCache>();
builder.Services.AddSingleton<ILicenseNotice, Tabsan.EduSphere.Infrastructure.Licensing.LicenseNoticeReader>();

// ── Module entitlement ──────────────────────────────────────────────────────────
builder.Services.AddMemoryCache();
var redisConnectionString = builder.Configuration["ScaleOut:RedisConnectionString"];
if (!string.IsNullOrWhiteSpace(redisConnectionString))
{
    // Final-Touches Phase 34 Stage 2.3 — force shared distributed cache in production so cached state stays node-agnostic.
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
        options.InstanceName = builder.Configuration["ScaleOut:RedisInstanceName"] ?? "Tabsan.EduSphere:";
    });
}
else
{
    if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
    {
        throw new InvalidOperationException("ScaleOut:RedisConnectionString is required outside Development/Testing to keep distributed cache state stateless across API instances.");
    }

    // Final-Touches Phase 34 Stage 2.3 — allow local in-memory cache only for developer/test runs.
    builder.Services.AddDistributedMemoryCache();
}
builder.Services.AddScoped<IModuleEntitlementResolver, ModuleEntitlementResolver>();
builder.Services.AddScoped<ModuleEntitlementResolver>(); // concrete needed by LicenseController
// Final-Touches Phase 28 Stage 28.3 — storage provider abstraction for file/media workflows.
builder.Services.AddConfiguredMediaStorage(builder.Configuration);

// ── Phase 2: Academic repositories ─────────────────────────────────────────────
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IAcademicProgramRepository, AcademicProgramRepository>();
builder.Services.AddScoped<ISemesterRepository, SemesterRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
builder.Services.AddScoped<IStudentProfileRepository, StudentProfileRepository>();
builder.Services.AddScoped<IRegistrationWhitelistRepository, RegistrationWhitelistRepository>();
builder.Services.AddScoped<IFacultyAssignmentRepository, FacultyAssignmentRepository>();
builder.Services.AddScoped<IAdminAssignmentRepository, AdminAssignmentRepository>();

// ── Application services ────────────────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IModuleService, ModuleService>();
// Phase 2 application services
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IStudentRegistrationService, StudentRegistrationService>();

// ── Phase 3: Assignments and Results ───────────────────────────────────────────
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<IResultRepository, ResultRepository>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<IResultService, ResultService>();
builder.Services.AddScoped<IResultCalculationService, ResultCalculationService>();

// ── Phase 4: Notifications and Attendance ─────────────────────────────────
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddSingleton<NotificationFanoutQueue>();
builder.Services.AddSingleton<INotificationFanoutQueue>(sp => sp.GetRequiredService<NotificationFanoutQueue>());
builder.Services.AddHostedService<NotificationFanoutWorker>();
// Plan M4.3 — Web Push: VAPID keys (outside the repo), subscriptions, queued delivery.
builder.Services.Configure<Tabsan.EduSphere.Application.Interfaces.WebPushOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Interfaces.WebPushOptions.SectionName));
builder.Services.AddSingleton<Tabsan.EduSphere.Infrastructure.Notifications.VapidKeyStore>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Interfaces.IWebPushSender, Tabsan.EduSphere.Infrastructure.Notifications.WebPushSender>(c => c.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IPushSubscriptionRepository, Tabsan.EduSphere.Infrastructure.Repositories.PushSubscriptionRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IPushNotificationService, Tabsan.EduSphere.Application.Notifications.PushNotificationService>();
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.PushDispatchQueue>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Interfaces.IPushNotificationDispatcher>(sp => sp.GetRequiredService<Tabsan.EduSphere.API.Services.PushDispatchQueue>());
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.PushDispatchWorker>();
builder.Services.AddSingleton<ResultPublishJobQueue>();
builder.Services.AddSingleton<ResultPublishJobStore>();
builder.Services.AddHostedService<ResultPublishJobWorker>();
builder.Services.AddSingleton<ReportExportJobQueue>();
builder.Services.AddSingleton<ReportExportJobStore>();
builder.Services.AddHostedService<ReportExportJobWorker>();

// Final-Touches Phase 34 Stage 7.2 — queue platform selection (InMemory vs RabbitMq) for account-security offload workers.
builder.Services.Configure<QueuePlatformOptions>(builder.Configuration.GetSection("QueuePlatform"));
var queuePlatformProvider = builder.Configuration["QueuePlatform:Provider"]?.Trim() ?? "InMemory";
var useRabbitQueuePlatform = string.Equals(queuePlatformProvider, "RabbitMq", StringComparison.OrdinalIgnoreCase);
if (useRabbitQueuePlatform)
{
    builder.Services.AddSingleton<IAccountSecurityEmailQueue, RabbitMqAccountSecurityEmailQueue>();
    builder.Services.AddHostedService<RabbitMqAccountSecurityEmailWorker>();
}
else
{
    builder.Services.AddSingleton<InMemoryAccountSecurityEmailQueue>();
    builder.Services.AddSingleton<IAccountSecurityEmailQueue>(sp => sp.GetRequiredService<InMemoryAccountSecurityEmailQueue>());
    builder.Services.AddHostedService<InMemoryAccountSecurityEmailWorker>();
}
// ── Phase 5: Quizzes and FYP ──────────────────────────────────────────
builder.Services.AddScoped<IQuizRepository, QuizRepository>();
builder.Services.AddScoped<IFypRepository, FypRepository>();
builder.Services.AddScoped<IQuizService, QuizService>();
// Plan M2 — finished quiz scores feed the "Quiz" result component in the gradebook.
// Plan M6 — the quiz sync also refreshes outcome evidence.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Quizzes.QuizGradebookSync>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IQuizGradebookSync, Tabsan.EduSphere.Application.Outcomes.OutcomeAwareQuizGradebookSync>();
// Plan M2.2 — question banks + Excel import/export.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Quizzes.IQuestionBankService, Tabsan.EduSphere.Application.Quizzes.QuestionBankService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Quizzes.IQuestionBankSpreadsheet, Tabsan.EduSphere.Infrastructure.Reporting.QuestionBankSpreadsheet>();
builder.Services.AddScoped<IFypService, FypService>();

// ── Plan M5: LTI 1.3 / LTI Advantage platform ──
builder.Services.Configure<Tabsan.EduSphere.Application.Lti.LtiOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Lti.LtiOptions.SectionName));
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Lti.ILtiPlatformKeys, Tabsan.EduSphere.Infrastructure.Lti.LtiPlatformKeyStore>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Lti.ILtiToolJwtValidator, Tabsan.EduSphere.Infrastructure.Lti.LtiToolJwtValidator>(c => c.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ILtiRepository, Tabsan.EduSphere.Infrastructure.Repositories.LtiRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lti.LtiAdminService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lti.LtiDynamicRegistrationService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lti.LtiGradeBridge>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lti.LtiLaunchService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lti.LtiTokenService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lti.LtiAgsNrpsService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.LtiMaintenanceWorker>();

// ── Plan M6: learning outcomes & mastery ──
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IOutcomeRepository, Tabsan.EduSphere.Infrastructure.Repositories.OutcomeRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Outcomes.IOutcomeResultSync, Tabsan.EduSphere.Application.Outcomes.OutcomeResultSync>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Outcomes.OutcomeService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Outcomes.OutcomeReportService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Outcomes.IOutcomeDocuments, Tabsan.EduSphere.Infrastructure.Outcomes.OutcomeDocuments>();

// ── Plan M7: module items, progress and release conditions ──
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IModuleItemRepository, Tabsan.EduSphere.Infrastructure.Repositories.ModuleItemRepository>();
// Badges, course certificates and portfolios (completion badges follow course progress).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Achievements.IAchievementStore, Tabsan.EduSphere.Infrastructure.Achievements.AchievementStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Achievements.ICourseCertificatePdf, Tabsan.EduSphere.Infrastructure.Achievements.CourseCertificatePdf>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Achievements.AchievementService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.ICourseProgressListener>(sp => sp.GetRequiredService<Tabsan.EduSphere.Application.Achievements.AchievementService>());
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.ModuleItemService>();
// Course activities: wikis, glossaries, databases and branching lessons.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Activities.IActivityStore, Tabsan.EduSphere.Infrastructure.Lms.ActivityStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Activities.CourseActivityService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Activities.IVideoExtrasStore, Tabsan.EduSphere.Infrastructure.Lms.VideoExtrasStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Activities.VideoExtrasService>();

// ── Plan M13: SCORM 1.2 / 2004 packages (play links instead of sign-in for the player) and the xAPI statement store ──
builder.Services.Configure<Tabsan.EduSphere.Application.Lms.Scorm.ScormOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Lms.Scorm.ScormOptions.SectionName));
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Scorm.IScormRepository, Tabsan.EduSphere.Infrastructure.Repositories.ScormRepository>();
// Plan M14.2: with a shared object store (MediaStorage:Provider AzureBlob/S3) package files go there too.
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Lms.Scorm.IScormContentStore>(sp =>
    sp.GetService<Tabsan.EduSphere.Application.Interfaces.IObjectStore>() is { } objectStore
        ? new Tabsan.EduSphere.Infrastructure.Lms.ObjectStoreScormContentStore(objectStore, builder.Configuration["MediaStorage:KeyPrefix"])
        : new Tabsan.EduSphere.Infrastructure.Lms.LocalScormContentStore(
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<Tabsan.EduSphere.Application.Lms.Scorm.ScormOptions>>(), builder.Environment.ContentRootPath));
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Lms.Scorm.IScormPlayTokens, Tabsan.EduSphere.API.Services.ScormPlayTokens>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Scorm.ScormService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.ScormStructureUpgradeWorker>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.Scorm.XapiService>();

// ── Plan M8: late & missing policy, overrides, student groups, peer review ──
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IAssignmentPolicyRepository, Tabsan.EduSphere.Infrastructure.Repositories.AssignmentPolicyRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Assignments.AssignmentPolicyService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Assignments.IAssignmentPolicyService>(sp => sp.GetRequiredService<Tabsan.EduSphere.Application.Assignments.AssignmentPolicyService>());
builder.Services.AddScoped<Tabsan.EduSphere.Application.Assignments.GroupService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Assignments.PeerReviewService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.AssignmentPolicyWorker>();

// ── Plan M9: similarity (plagiarism) checking ──
builder.Services.Configure<Tabsan.EduSphere.Application.Similarity.SimilarityOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Similarity.SimilarityOptions.SectionName));
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ISimilarityRepository, Tabsan.EduSphere.Infrastructure.Repositories.SimilarityRepository>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Similarity.ISubmissionTextExtractor, Tabsan.EduSphere.Infrastructure.Similarity.SubmissionTextExtractor>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Similarity.ICopyleaksClient, Tabsan.EduSphere.Infrastructure.Similarity.CopyleaksClient>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<Tabsan.EduSphere.Application.Similarity.SimilarityService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.SimilarityWorker>();

// ── Plan M10: live classes (BigBlueButton / Zoom / Microsoft Teams / meeting links) ──
builder.Services.Configure<Tabsan.EduSphere.Application.LiveClasses.LiveClassOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.LiveClasses.LiveClassOptions.SectionName));
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ILiveClassRepository, Tabsan.EduSphere.Infrastructure.Repositories.LiveClassRepository>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Infrastructure.LiveClasses.BigBlueButtonProvider>(c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient<Tabsan.EduSphere.Infrastructure.LiveClasses.ZoomProvider>(c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient<Tabsan.EduSphere.Infrastructure.LiveClasses.TeamsProvider>(c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddTransient<Tabsan.EduSphere.Application.LiveClasses.IConferenceProvider>(sp => sp.GetRequiredService<Tabsan.EduSphere.Infrastructure.LiveClasses.BigBlueButtonProvider>());
builder.Services.AddTransient<Tabsan.EduSphere.Application.LiveClasses.IConferenceProvider>(sp => sp.GetRequiredService<Tabsan.EduSphere.Infrastructure.LiveClasses.ZoomProvider>());
builder.Services.AddTransient<Tabsan.EduSphere.Application.LiveClasses.IConferenceProvider>(sp => sp.GetRequiredService<Tabsan.EduSphere.Infrastructure.LiveClasses.TeamsProvider>());
// Microsoft Teams link: attendance from Teams classes (matched to students) and the saved Teams chat. TeamsService also reads
// a Teams class's attendance just before LiveClassService marks it.
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ITeamsRepository, Tabsan.EduSphere.Infrastructure.Repositories.TeamsRepository>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Teams.ITeamsGraph, Tabsan.EduSphere.Infrastructure.Teams.TeamsGraphClient>(c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddScoped<Tabsan.EduSphere.Application.Teams.TeamsService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.LiveClasses.ILiveMeetingImporter>(sp => sp.GetRequiredService<Tabsan.EduSphere.Application.Teams.TeamsService>());
builder.Services.AddScoped<Tabsan.EduSphere.Application.LiveClasses.LiveClassService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.LiveClassWorker>();

// ── Plan M3: submission history, grading workspace, annotations, document conversion ──
builder.Services.Configure<Tabsan.EduSphere.Infrastructure.Documents.DocumentConversionOptions>(
    builder.Configuration.GetSection(Tabsan.EduSphere.Infrastructure.Documents.DocumentConversionOptions.SectionName));
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ISubmissionWorkspaceRepository, Tabsan.EduSphere.Infrastructure.Repositories.SubmissionWorkspaceRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISubmissionWorkspaceService, Tabsan.EduSphere.Application.Assignments.SubmissionWorkspaceService>();
// Plan M6 — the assignment sync also refreshes outcome evidence.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Assignments.AssignmentGradebookSync>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IAssignmentGradebookSync, Tabsan.EduSphere.Application.Outcomes.OutcomeAwareAssignmentGradebookSync>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISubmissionConversionProcessor, Tabsan.EduSphere.Application.Assignments.SubmissionConversionProcessor>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Interfaces.IAnnotatedPdfRenderer, Tabsan.EduSphere.Infrastructure.Documents.AnnotatedPdfRenderer>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Interfaces.IDocumentConverter, Tabsan.EduSphere.Infrastructure.Documents.GotenbergDocumentConverter>((sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<Tabsan.EduSphere.Infrastructure.Documents.DocumentConversionOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 10, 600));
    if (Uri.TryCreate(options.GotenbergUrl, UriKind.Absolute, out var gotenberg))
        client.BaseAddress = new Uri(gotenberg.ToString().TrimEnd('/') + "/");
});
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.SubmissionConversionWorker>();

// ── Phase 6: AI Chat and Analytics ───────────────────────────────────
builder.Services.AddScoped<IAiChatRepository, AiChatRepository>();
builder.Services.AddScoped<IAiChatService, AiChatService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddSingleton<AnalyticsExportJobQueue>();
builder.Services.AddSingleton<AnalyticsExportJobStore>();
builder.Services.AddHostedService<AnalyticsExportJobWorker>();
// LLM HTTP client — the provider is AiChat:Provider: "Anthropic" (Claude, Messages API) or "OpenAI" (default: OpenAI,
// Azure OpenAI, Ollama and other OpenAI-compatible services at AiChat:BaseUrl). The key is AiChat:ApiKey.
if (string.Equals(builder.Configuration["AiChat:Provider"], "Anthropic", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHttpClient<ILlmClient, AnthropicLlmClient>((sp, client) =>
    {
        var cfg = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
        client.BaseAddress = new Uri(string.IsNullOrWhiteSpace(cfg["AiChat:BaseUrl"]) ? "https://api.anthropic.com/" : cfg["AiChat:BaseUrl"]!);
        client.Timeout = TimeSpan.FromMinutes(3);
        client.DefaultRequestHeaders.Add("anthropic-version", AnthropicLlmClient.ApiVersion);
        var apiKey = cfg["AiChat:ApiKey"] ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(apiKey)) client.DefaultRequestHeaders.Add("x-api-key", apiKey);
    });
}
else
{
    builder.Services.AddHttpClient<ILlmClient, OpenAiLlmClient>((sp, client) =>
    {
        var cfg = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
        client.BaseAddress = new Uri(cfg["AiChat:BaseUrl"] ?? "https://api.openai.com/");
        // A local model (Ollama) can take well over a minute for its first answer while it loads.
        client.Timeout = TimeSpan.FromMinutes(3);
        var apiKey = cfg["AiChat:ApiKey"] ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(apiKey))
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
    });
}
// What the AI assistant knows about EduSphere: the Markdown user guides, copied next to the API into "Knowledge"
// (AiChat:KnowledgePath to use another folder). Updating the guides updates the answers; nothing is retrained.
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
    var folder = cfg["AiChat:KnowledgePath"] is { Length: > 0 } p ? p : Path.Combine(AppContext.BaseDirectory, "Knowledge");
    var kb = Tabsan.EduSphere.Application.AiChat.HelpKnowledgeBase.FromFolder(folder);
    Console.WriteLine($"[Startup] AI assistant knowledge: {kb.Count} guide sections from {folder}");
    return kb;
});
// Teacher AI tools (Plan: question drafts, rubric drafts, rewriting lesson text) use the same client.
builder.Services.AddScoped<Tabsan.EduSphere.Application.AiTools.TeacherAiService>();
// Plan M19.8: where students may use the assistant, and the AI use log.
builder.Services.AddScoped<Tabsan.EduSphere.Application.AiTools.IAiGovernanceStore, Tabsan.EduSphere.Infrastructure.AiTools.AiGovernanceStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.AiTools.AiGovernanceService>();

// ── Phase 8: Student Lifecycle & Account Security ───────────────────────
builder.Services.AddScoped<IStudentLifecycleRepository, StudentLifecycleRepository>();
builder.Services.AddScoped<IStudentLifecycleService, StudentLifecycleService>();
builder.Services.AddScoped<IAccountSecurityService, AccountSecurityService>();
builder.Services.AddScoped<ICsvRegistrationImportService, CsvRegistrationImportService>();

// ── Phase 4: CSV User Import (P4-S1-01) ──────────────────────────────────
builder.Services.AddScoped<IUserImportService, UserImportService>();

// ── Phase 9: Timetable, Report Settings, Module Roles, Theme ─────────────
builder.Services.AddScoped<ITimetableRepository, TimetableRepository>();
builder.Services.AddScoped<IBuildingRoomRepository, BuildingRoomRepository>();
builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();
builder.Services.AddScoped<ITimetableExcelExporter, TimetableExcelExporter>();
builder.Services.AddScoped<ITimetablePdfExporter, TimetablePdfExporter>();
builder.Services.AddScoped<ITimetableService, TimetableService>();
builder.Services.AddScoped<IBuildingRoomService, BuildingRoomService>();
builder.Services.AddScoped<IReportSettingsService, ReportSettingsService>();
builder.Services.AddScoped<IModuleRolesService, ModuleRolesService>();
builder.Services.AddScoped<IThemeService, ThemeService>();
builder.Services.AddScoped<ISidebarMenuService, SidebarMenuService>();
builder.Services.AddScoped<IPortalBrandingService, PortalBrandingService>();
// Plan M11 — languages: institution default, API text translations.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Localization.IPortalLanguageService, Tabsan.EduSphere.Application.Localization.PortalLanguageService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Localization.ITextLocalizer, Tabsan.EduSphere.Application.Localization.TextLocalizer>();
// Plan M12 — the mobile app: config, sign-in hand-off, home/timetable/children, devices and native push (FCM), crash reports.
builder.Services.Configure<Tabsan.EduSphere.Application.Mobile.MobileOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Mobile.MobileOptions.SectionName));
builder.Services.AddHttpClient(Tabsan.EduSphere.Infrastructure.Mobile.FcmPushSender.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Mobile.INativePushSender, Tabsan.EduSphere.Infrastructure.Mobile.FcmPushSender>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IMobileRepository, Tabsan.EduSphere.Infrastructure.Repositories.MobileRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Mobile.IMobileQueries, Tabsan.EduSphere.Infrastructure.Mobile.MobileQueries>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Mobile.IMobileService, Tabsan.EduSphere.Application.Mobile.MobileService>();
builder.Services.AddScoped<ITenantOperationsService, TenantOperationsService>();
builder.Services.AddScoped<IFeatureFlagService, FeatureFlagService>();

// ── Phase 10: Password history ────────────────────────────────────────────
builder.Services.AddScoped<IPasswordHistoryRepository, Tabsan.EduSphere.Infrastructure.Repositories.PasswordHistoryRepository>();

// ── Phase 12: Reporting ───────────────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IReportRepository, Tabsan.EduSphere.Infrastructure.Reporting.ReportRepository>();
builder.Services.AddScoped<IReportService, Tabsan.EduSphere.Infrastructure.Reporting.ReportService>();

// ── Phase 12: Academic Calendar ───────────────────────────────────────────
builder.Services.AddScoped<IAcademicDeadlineRepository, AcademicDeadlineRepository>();
builder.Services.AddScoped<IAcademicCalendarService, AcademicCalendarService>();
// One calendar (homework, quizzes, live classes, key dates), its private feed link and due-date reminders.
builder.Services.Configure<Tabsan.EduSphere.Application.Calendar.CalendarOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Calendar.CalendarOptions.SectionName));
builder.Services.PostConfigure<Tabsan.EduSphere.Application.Calendar.CalendarOptions>(o =>
{
    // Links in calendar entries go to the portal: the calendar's own setting, else the address the app is given.
    if (string.IsNullOrWhiteSpace(o.PortalBaseUrl))
        o.PortalBaseUrl = builder.Configuration["Mobile:PortalBaseUrl"] is { Length: > 0 } mobile ? mobile : builder.Configuration["LiveClasses:PortalBaseUrl"];
});
builder.Services.AddScoped<Tabsan.EduSphere.Application.Calendar.ICalendarQueries, Tabsan.EduSphere.Infrastructure.Calendar.CalendarQueries>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Calendar.CalendarService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.DueReminderWorker>();
// Messages between teachers, students, parents and the school office.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Messaging.IMessagingQueries, Tabsan.EduSphere.Infrastructure.Messaging.MessagingQueries>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Messaging.ISafeguardingStore, Tabsan.EduSphere.Infrastructure.Messaging.SafeguardingStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Messaging.MessageSafeguardingService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Messaging.MessagingService>();
// Course copy (last term's course into this term's) and course templates.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.ICourseCopyStore, Tabsan.EduSphere.Infrastructure.Lms.CourseCopyStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.CourseCopyService>();
// School news, events and online forms.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.ICommunityStore, Tabsan.EduSphere.Infrastructure.Community.CommunityStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.CommunityService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.CommunityWorker>();
// Pastoral care and wellbeing: notes, support plans, check-ins and the wellbeing team (plan reviews and follow-ups reminded every minute).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Pastoral.IPastoralStore, Tabsan.EduSphere.Infrastructure.Pastoral.PastoralStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Pastoral.PastoralService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.PastoralWorker>();

// Insights: students at risk (an explained score per student and course; teachers told about newly high-risk students)
// and the custom report builder (saved, shared and scheduled reports).
builder.Services.Configure<Tabsan.EduSphere.Application.Insights.RiskModelOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Insights.RiskModelOptions.Section));
builder.Services.AddScoped<Tabsan.EduSphere.Application.Insights.IRiskStore, Tabsan.EduSphere.Infrastructure.Insights.RiskStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Insights.AtRiskService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Insights.IReportBuilderStore, Tabsan.EduSphere.Infrastructure.Insights.ReportBuilderStore>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Insights.IReportFileWriter, Tabsan.EduSphere.Infrastructure.Insights.ReportFileWriter>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Insights.ReportBuilderService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.InsightsWorker>();

// Bookings: parent–teacher interviews and office hours (reminders sent by the community worker).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.IBookingStore, Tabsan.EduSphere.Infrastructure.Community.BookingStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.BookingService>();

// House points: houses, members, points and the leaderboard.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Pastoral.IHouseStore, Tabsan.EduSphere.Infrastructure.Pastoral.HouseStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Pastoral.HousePointsService>();
// Absence alerts: parents told the same day when their child is marked absent or late; they explain it in the app.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Attendance.IAbsenceStore, Tabsan.EduSphere.Infrastructure.Attendance.AbsenceStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Attendance.AbsenceAlertService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.AbsenceAlertWorker>();

// Plan M19.4: medical records (admins keep them, teachers see alerts, parents add to their child's); medicine expiry reminders.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Medical.IMedicalStore, Tabsan.EduSphere.Infrastructure.Medical.MedicalStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Medical.MedicalRecordService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.MedicineExpiryWorker>();
// Plan M19.9: the class builder (friendship and separation requests, balanced classes).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Classes.IClassPlanStore, Tabsan.EduSphere.Infrastructure.Classes.ClassPlanStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Classes.ClassPlanService>();
// Plan M19.10: booking rooms and equipment (with the timetable's lessons).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Facilities.IFacilityStore, Tabsan.EduSphere.Infrastructure.Facilities.FacilityStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Facilities.FacilityService>();
// Plan M19.11: message templates and groups; messages also by email and SMS (sent in the background).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Messaging.IMessageToolsStore, Tabsan.EduSphere.Infrastructure.Messaging.MessageToolsStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Messaging.MessageToolsService>();
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.DirectMessageSender>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Messaging.IDirectMessageSender>(sp => sp.GetRequiredService<Tabsan.EduSphere.API.Services.DirectMessageSender>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<Tabsan.EduSphere.API.Services.DirectMessageSender>());
// Plan M19.12: sports teams, fixtures and results, and choosing a sport.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Sports.ISportsStore, Tabsan.EduSphere.Infrastructure.Sports.SportsStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Sports.SportsService>();
// Plan M19.13: students' notebooks.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.INotebookStore, Tabsan.EduSphere.Infrastructure.Lms.NotebookStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Lms.NotebookService>();
// Plan M19.14: signing in with a QR card.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Auth.ICardSignInStore, Tabsan.EduSphere.Infrastructure.Auth.CardSignInStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Auth.CardSignInService>();
// Plan M20.1: school reports (teachers' comments, approval, publishing to families, PDF).
builder.Services.AddScoped<Tabsan.EduSphere.Application.SchoolReports.ISchoolReportStore, Tabsan.EduSphere.Infrastructure.SchoolReports.SchoolReportStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.SchoolReports.SchoolReportService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.SchoolReports.ISchoolReportPdf, Tabsan.EduSphere.Infrastructure.SchoolReports.SchoolReportPdf>();
// Plan M19.5: excursions (approval steps, consent and payment in one step, the roll with medical alerts).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.IExcursionStore, Tabsan.EduSphere.Infrastructure.Community.ExcursionStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.ExcursionService>();
// Plan M19.7: polls in news, courses and the app.
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.IPollStore, Tabsan.EduSphere.Infrastructure.Community.PollStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Community.PollService>();
// Plan M19.6: email summaries of unread notifications.
builder.Services.Configure<Tabsan.EduSphere.Application.Notifications.EmailDigestOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.Application.Notifications.EmailDigestOptions.SectionName));
builder.Services.PostConfigure<Tabsan.EduSphere.Application.Notifications.EmailDigestOptions>(o => { if (string.IsNullOrWhiteSpace(o.SigningKey)) o.SigningKey = builder.Configuration["JwtSettings:SecretKey"] ?? string.Empty; });
builder.Services.AddScoped<Tabsan.EduSphere.Application.Notifications.IEmailDigestStore, Tabsan.EduSphere.Infrastructure.Notifications.EmailDigestStore>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Notifications.EmailDigestService>();
builder.Services.AddHostedService<Tabsan.EduSphere.API.Services.EmailDigestWorker>();

// ── Phase 13: Global Search ───────────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISearchRepository, Tabsan.EduSphere.Infrastructure.Repositories.SearchRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISearchService, Tabsan.EduSphere.Application.Search.SearchService>();

// ── Phase 14: Helpdesk / Support Ticketing ────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IHelpdeskRepository, Tabsan.EduSphere.Infrastructure.Repositories.HelpdeskRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IHelpdeskService, Tabsan.EduSphere.Application.Helpdesk.HelpdeskService>();

// ── Phase 15: Enrollment Rules Engine ────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IPrerequisiteRepository, Tabsan.EduSphere.Infrastructure.Repositories.PrerequisiteRepository>();

// ── Phase 16: Faculty Grading System ─────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IGradebookRepository, Tabsan.EduSphere.Infrastructure.Repositories.GradebookRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IGradebookService, Tabsan.EduSphere.Application.Assignments.GradebookService>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IRubricRepository, Tabsan.EduSphere.Infrastructure.Repositories.RubricRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IRubricService, Tabsan.EduSphere.Application.Assignments.RubricService>();

// ── Phase 17: Degree Audit System ─────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IDegreeAuditRepository, Tabsan.EduSphere.Infrastructure.Repositories.DegreeAuditRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IDegreeAuditService, Tabsan.EduSphere.Application.Academic.DegreeAuditService>();

// ── Phase 18: Graduation Workflow ──────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IGraduationRepository, Tabsan.EduSphere.Infrastructure.Repositories.GraduationRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ICertificateGenerator, Tabsan.EduSphere.Infrastructure.Services.CertificateGenerator>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IGraduationService, Tabsan.EduSphere.Application.Academic.GraduationService>();

// ── Phase 19: Advanced Course Creation & Grading Config ────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ICourseService, Tabsan.EduSphere.Application.Academic.CourseService>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ICourseGradingRepository, Tabsan.EduSphere.Infrastructure.Repositories.CourseGradingRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ICourseGradingService, Tabsan.EduSphere.Application.Academic.CourseGradingService>();

// ── Phase 20: Learning Management System (LMS) ─────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ILmsRepository, Tabsan.EduSphere.Infrastructure.Repositories.LmsRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IDiscussionRepository, Tabsan.EduSphere.Infrastructure.Repositories.DiscussionRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IAnnouncementRepository, Tabsan.EduSphere.Infrastructure.Repositories.AnnouncementRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ICourseMaterialRepository, Tabsan.EduSphere.Infrastructure.Repositories.CourseMaterialRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ILmsService, Tabsan.EduSphere.Application.Lms.LmsService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IDiscussionService, Tabsan.EduSphere.Application.Lms.DiscussionService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IAnnouncementService, Tabsan.EduSphere.Application.Lms.AnnouncementService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ICourseMaterialService, Tabsan.EduSphere.Application.Lms.CourseMaterialService>();

// ── Phase 21: Study Planner ──────────────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IStudyPlanRepository, Tabsan.EduSphere.Infrastructure.Repositories.StudyPlanRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IStudyPlanService, Tabsan.EduSphere.Application.StudyPlanner.StudyPlanService>();

// ── Phase 22: External Integrations ──────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IAccreditationRepository, Tabsan.EduSphere.Infrastructure.Repositories.AccreditationRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IAccreditationService, Tabsan.EduSphere.Application.Services.AccreditationService>();
builder.Services.AddHttpClient<Tabsan.EduSphere.Application.Interfaces.ILibraryService, Tabsan.EduSphere.Application.Services.LibraryService>();
// ── Degree/Transcript Generation: modular add-on services (isolated, add-only) ───
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.TemplateExportService>();
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.HtmlCertificateService>();
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.TemplateProcessorService>();
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.QRCodeService>();
builder.Services.AddSingleton<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.IPdfConverterAdapter, Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.LibreOfficePdfConverterAdapter>();
builder.Services.AddScoped<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.TemplateUploadService>();
builder.Services.AddScoped<Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration.DocumentGenerationService>();
// ── Phase 23: Core Policy Foundation ────────────────────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IInstitutionPolicyService, Tabsan.EduSphere.Application.Services.InstitutionPolicyService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IInstitutionVisibilityService, Tabsan.EduSphere.Application.Services.InstitutionVisibilityService>();
// ── Phase 24: Dynamic Module and UI Composition ───────────────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IModuleRegistryService, Tabsan.EduSphere.Application.Modules.ModuleRegistryService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Interfaces.ILabelService, Tabsan.EduSphere.Application.Services.LabelService>();
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Interfaces.IDashboardCompositionService, Tabsan.EduSphere.Application.Services.DashboardCompositionService>();
// ── Phase 25: Academic Engine Unification ─────────────────────────────────────
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Interfaces.IResultStrategyResolver, Tabsan.EduSphere.Application.Academic.ResultStrategyResolver>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IInstitutionGradingProfileRepository, Tabsan.EduSphere.Infrastructure.Repositories.InstitutionGradingProfileRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IInstitutionGradingService, Tabsan.EduSphere.Application.Academic.InstitutionGradingService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IProgressionService, Tabsan.EduSphere.Application.Academic.ProgressionService>();
// ── Phase 26: School and College Functional Expansion ───────────────────────
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.ISchoolStreamRepository, Tabsan.EduSphere.Infrastructure.Repositories.SchoolStreamRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IReportCardRepository, Tabsan.EduSphere.Infrastructure.Repositories.ReportCardRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IBulkPromotionRepository, Tabsan.EduSphere.Infrastructure.Repositories.BulkPromotionRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Domain.Interfaces.IParentStudentLinkRepository, Tabsan.EduSphere.Infrastructure.Repositories.ParentStudentLinkRepository>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISchoolStreamService, Tabsan.EduSphere.Application.Academic.SchoolStreamService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IReportCardService, Tabsan.EduSphere.Application.Academic.ReportCardService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IBulkPromotionService, Tabsan.EduSphere.Application.Academic.BulkPromotionService>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IParentPortalService, Tabsan.EduSphere.Application.Academic.ParentPortalService>();
// Parent links screen: name searches for Parent accounts and School students (2026-10-30).
builder.Services.AddScoped<Tabsan.EduSphere.Application.Academic.IParentLinkDirectory, Tabsan.EduSphere.Infrastructure.Repositories.ParentLinkDirectory>();
// ── Phase 27: University Portal Parity and Student Experience ───────────────
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IPortalCapabilityMatrixService, Tabsan.EduSphere.Application.Services.PortalCapabilityMatrixService>();
// ── Phase 30: Integration Gateway Layer ─────────────────────────────────────
builder.Services.Configure<IntegrationGatewayOptions>(builder.Configuration.GetSection("IntegrationGateway"));
builder.Services.AddSingleton<Tabsan.EduSphere.Application.Interfaces.IOutboundIntegrationGateway, ResilientOutboundIntegrationGateway>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISupportTicketingProvider, Tabsan.EduSphere.Infrastructure.Integrations.InAppSupportTicketingProvider>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IAnnouncementBroadcastProvider, Tabsan.EduSphere.Infrastructure.Integrations.InAppAnnouncementBroadcastProvider>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.IEmailDeliveryProvider, Tabsan.EduSphere.Infrastructure.Integrations.SmtpEmailDeliveryProvider>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ISmsDeliveryProvider, Tabsan.EduSphere.Infrastructure.Integrations.TwilioSmsDeliveryProvider>();
builder.Services.AddScoped<Tabsan.EduSphere.Application.Interfaces.ICommunicationIntegrationService, Tabsan.EduSphere.Application.Services.CommunicationIntegrationService>();
// ── Rate limiting (OWASP hardening) ─────────────────────────────────────
builder.Services.AddRateLimiter(opts =>
{
    // Global sliding window: 100 requests per minute per IP.
    opts.AddSlidingWindowLimiter("global", o =>
    {
        o.PermitLimit       = 100;
        o.Window            = TimeSpan.FromMinutes(1);
        o.SegmentsPerWindow = 6;
        o.QueueLimit        = 0;
    });
    // Stricter limit for authentication endpoints: 10 per minute per IP.
    opts.AddSlidingWindowLimiter("auth", o =>
    {
        o.PermitLimit       = 10;
        o.Window            = TimeSpan.FromMinutes(1);
        o.SegmentsPerWindow = 6;
        o.QueueLimit        = 0;
    });
    opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Plan M14.2 — limits for every request: per API token, per signed-in user, otherwise per client address.
    opts.GlobalLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<HttpContext, string>(Tabsan.EduSphere.API.Services.ApiRateLimiting.Partition);
    opts.OnRejected = Tabsan.EduSphere.API.Services.ApiRateLimiting.OnRejectedAsync;
});
builder.Services.Configure<Tabsan.EduSphere.API.Services.ApiRateLimitOptions>(builder.Configuration.GetSection(Tabsan.EduSphere.API.Services.ApiRateLimitOptions.SectionName));

// ── CORS (configured from AppSettings:CorsOrigins) ───────────────────────────
var corsOrigins = builder.Configuration.GetSection("AppSettings:CorsOrigins").Get<string[]>() ?? [];
if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing") && corsOrigins.Length == 0)
{
    throw new InvalidOperationException("AppSettings:CorsOrigins must include at least one origin outside Development.");
}
if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(corsOpts =>
        corsOpts.AddPolicy("AllowConfiguredOrigins", policy =>
            policy.WithOrigins(corsOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials()));
}

// ── Forwarded headers (reverse proxy: IIS / nginx / Cloudflare) ──────────────
if (useForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(fwdOpts =>
    {
        fwdOpts.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
        fwdOpts.RequireHeaderSymmetry = builder.Configuration.GetValue("ReverseProxy:RequireHeaderSymmetry", true);
        fwdOpts.ForwardLimit = builder.Configuration.GetValue<int?>("ReverseProxy:ForwardLimit") ?? 2;
        fwdOpts.KnownNetworks.Clear();
        fwdOpts.KnownProxies.Clear();

        foreach (var proxyIp in configuredKnownProxies)
        {
            if (IPAddress.TryParse(proxyIp, out var parsedIp))
            {
                fwdOpts.KnownProxies.Add(parsedIp);
            }
        }
    });
}

// ── ISO 27001 & ISO 9001 Compliance Services ─────────────────────────────
// Phase 3: Login Activity Monitoring
builder.Services.AddScoped<ILoginActivityService, Tabsan.EduSphere.Infrastructure.Activity.LoginActivityService>();
builder.Services.AddScoped<ILoginActivityRepository, Tabsan.EduSphere.Infrastructure.Repositories.LoginActivityRepository>();
// Phase 4: Backup & DR
builder.Services.AddScoped<IBackupService, Tabsan.EduSphere.Infrastructure.Backup.BackupService>();
builder.Services.AddScoped<IBackupLogRepository, Tabsan.EduSphere.Infrastructure.Repositories.BackupLogRepository>();
// Phase 5: Data Protection
var encryptionMasterKey = builder.Configuration["Security:EncryptionMasterKey"] ?? "TabsanEduSphereDevKey2024!";
builder.Services.AddScoped<IEncryptionService>(_ => new Tabsan.EduSphere.Infrastructure.Security.EncryptionService(encryptionMasterKey));
builder.Services.AddScoped<IDataMaskingService, Tabsan.EduSphere.Infrastructure.Security.DataMaskingService>();
builder.Services.AddScoped<IDataClassificationService, Tabsan.EduSphere.Infrastructure.DataProtection.DataClassificationService>();
builder.Services.AddScoped<IDataClassificationRepository, Tabsan.EduSphere.Infrastructure.Repositories.DataClassificationRepository>();
// Phase 6: Incident Management
builder.Services.AddScoped<IIncidentService, Tabsan.EduSphere.Infrastructure.Incidents.IncidentService>();
builder.Services.AddScoped<IIncidentRepository, Tabsan.EduSphere.Infrastructure.Repositories.IncidentRepository>();
// Phase 7: Policy Documents
builder.Services.AddScoped<IPolicyDocumentService, Tabsan.EduSphere.Infrastructure.Documents.PolicyDocumentService>();
builder.Services.AddScoped<IPolicyDocumentRepository, Tabsan.EduSphere.Infrastructure.Repositories.PolicyDocumentRepository>();
// Phase 8: Backup Verification
builder.Services.AddScoped<IBackupVerificationRepository, Tabsan.EduSphere.Infrastructure.Repositories.BackupVerificationRepository>();
builder.Services.AddScoped<IBackupVerificationService, Tabsan.EduSphere.Infrastructure.Backup.BackupVerificationService>();
// Phase 9: Data Integrity
builder.Services.AddScoped<IDataIntegrityService, Tabsan.EduSphere.Infrastructure.Integrity.DataIntegrityService>();
// Phase 10: Compliance Dashboard
builder.Services.AddScoped<IComplianceDashboardService, Tabsan.EduSphere.Infrastructure.Compliance.ComplianceDashboardService>();

// ── Health checks ─────────────────────────────────────────────────────────────
builder.Services.AddHealthChecks();

// ── Request body size limits (5 MB max — OWASP resource protection) ──────────
builder.Services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(
    opts => opts.Limits.MaxRequestBodySize = 5 * 1024 * 1024);
builder.Services.Configure<IISServerOptions>(
    opts => opts.MaxRequestBodySize = 5 * 1024 * 1024);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(
    opts => opts.MultipartBodyLengthLimit = 5 * 1024 * 1024);

builder.Services.AddHostedService<LicenseCheckWorker>();
builder.Services.AddHostedService<AttendanceAlertJob>();

// Final-Touches Phase 9 Stage 9.3 — full-stack health checks for database, memory, CPU, network, and error rate.
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseConnectivityHealthCheck>("database", tags: ["ready", "db"])
    .AddCheck<MemoryPressureHealthCheck>("memory", tags: ["live", "resource"])
    .AddCheck<CpuPressureHealthCheck>("cpu", tags: ["live", "resource"])
    .AddCheck<NetworkStackHealthCheck>("network", tags: ["live", "network"])
    .AddCheck<ErrorRateHealthCheck>("error-rate", tags: ["live", "slo"]);

// ── Email ─────────────────────────────────────────────────────────────────────────
builder.Services.AddScoped<IEmailSender, Tabsan.EduSphere.Infrastructure.Email.MailKitEmailSender>();
builder.Services.AddSingleton<IEmailTemplateRenderer, Tabsan.EduSphere.Infrastructure.Email.EmailTemplateRenderer>();

// ── FluentValidation ───────────────────────────────────────────────────────────
builder.Services.AddValidatorsFromAssemblyContaining<Tabsan.EduSphere.Application.Validators.LoginRequestValidator>();
builder.Services.AddFluentValidationAutoValidation();

// ── API infrastructure ──────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews(options =>
    {
        // Plan M11 — messages and validation errors in the caller's language.
        options.Filters.Add<LocalizedResponseFilter>();
        // Nobody opens or changes another school's records, and students and parents only reach their own (see SchoolBoundaryFilter).
        options.Filters.Add<Tabsan.EduSphere.API.Authorization.SchoolBoundaryFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new Tabsan.EduSphere.API.Services.EnumNameOrNumberConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Plan M14.3 — the public REST API reference (OpenAPI v1). See Docs/Public-API.md.
    c.SwaggerDoc("v1", new()
    {
        Title = "Tabsan EduSphere API",
        Version = "v1",
        Description = "REST API of Tabsan EduSphere. Routes start with /api/v1/; changes within v1 are additive (new endpoints, new optional fields). "
            + "Authenticate with a sign-in token (Bearer JWT) or a personal access token created on the API Tokens page (Bearer esk_…). "
            + "Requests are limited per token, per user and per address (429 with Retry-After). JSON uses camelCase and omits null fields; "
            + "errors return { \"message\": \"…\" }. Send Accept-Language (en, ur, ar) for translated messages."
    });
    var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);

    // Add JWT bearer button to Swagger UI for easy manual testing.
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description  = "A sign-in JWT, or a personal access token (esk_…) from the API Tokens page — without the 'Bearer ' prefix"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ── Seed database on startup ─────────────────────────────────────────────────────
var setupService = app.Services.GetRequiredService<IDatabaseSetupService>();
// A missing database is fine here: DatabaseSeeder's migrations create it (fresh install, dropped test database).
var startupDatabaseValidation = await setupService.ValidateCurrentConnectionAsync(force: true, CancellationToken.None, allowMissingDatabase: true);
if (startupDatabaseValidation.Success)
{
    // Testing creates its own accounts, so only real environments insist on TABSAN_SUPER_PASSWORD for a new database.
    await DatabaseSeeder.SeedAsync(app.Services, requireSuperAdminPassword: !app.Environment.IsEnvironment("Testing"));
}
else
{
    app.Logger.LogWarning("Database setup required before normal startup path: {Message}", startupDatabaseValidation.Message);
}

// ── HTTP pipeline ────────────────────────────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();
// Plan M11 — Accept-Language (ur / ar) sets the language of messages, validation errors, emails and PDFs.
app.UseMiddleware<RequestLanguageMiddleware>();

if (useForwardedHeaders)
{
    app.UseForwardedHeaders();
}

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("AppSettings:EnableSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}
app.UseResponseCompression();
// Final-Touches Phase 9 Stage 9.2 — capture rolling request timings for p50/p95/p99 SLO summaries.
app.Use(async (context, next) =>
{
    var observabilityMetrics = context.RequestServices.GetRequiredService<ObservabilityMetrics>();
    var startTimestamp = Stopwatch.GetTimestamp();

    try
    {
        await next();
    }
    finally
    {
        var duration = Stopwatch.GetElapsedTime(startTimestamp);
        observabilityMetrics.RecordRequest(duration, context.Response.StatusCode);
    }
});
// Serve uploaded branding assets (e.g., /portal-uploads/logo.png) from API wwwroot.
var apiWebRoot = app.Environment.WebRootPath;
if (string.IsNullOrWhiteSpace(apiWebRoot))
{
    apiWebRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
}
Directory.CreateDirectory(apiWebRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(apiWebRoot)
});
if (exposeInstanceHeader)
{
    // Final-Touches Phase 34 Stage 2.1 — emit node identity so balancer distribution can be observed.
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-EduSphere-Instance"] = runtimeInstanceId;
        await next();
    });
}
app.UseSecurityHeaders();
if (corsOrigins.Length > 0)
{
    app.UseCors("AllowConfiguredOrigins");
}
app.UseMiddleware<DatabaseSetupGateMiddleware>();
// P2-S3-02: Reject requests from domains that do not match the activated license domain.
app.UseMiddleware<LicenseDomainMiddleware>();
app.UseAuthentication();
// Plan M14.3 — read-only API tokens only read; tokens cannot manage tokens.
app.UseMiddleware<Tabsan.EduSphere.API.Services.ApiTokenGuardMiddleware>();
// Plan M14.2 — after authentication, so requests are limited per user or API token rather than per address.
app.UseRateLimiter();
app.UseMiddleware<Tabsan.EduSphere.API.Middleware.ModuleLicenseEnforcementMiddleware>();
// Read-only mode when the license is missing, expired or fails tamper checks.
app.UseMiddleware<Tabsan.EduSphere.API.Middleware.LicenseReadOnlyMiddleware>();
app.UseAuthorization();
// Phase 23 — resolve institution policy snapshot once per request (after auth)
app.UseMiddleware<Tabsan.EduSphere.API.Middleware.InstitutionContextMiddleware>();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();
app.MapHealthChecks("/health");
app.MapPrometheusScrapingEndpoint("/metrics").AllowAnonymous();
app.MapGet("/health/instance", () => Results.Ok(new
{
    status = "ok",
    instanceId = runtimeInstanceId,
    processId = Environment.ProcessId,
    machine = Environment.MachineName,
    uptimeSeconds = (long)(DateTimeOffset.UtcNow - processStartUtc).TotalSeconds,
    version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown"
})).AllowAnonymous();
app.MapGet("/health/observability", (ObservabilityMetrics observabilityMetrics) => Results.Ok(observabilityMetrics.GetSnapshot())).AllowAnonymous();
app.MapGet("/health/background-jobs", (
    [Microsoft.AspNetCore.Mvc.FromServices] BackgroundJobHealthTracker backgroundJobHealthTracker,
    IOptions<BackgroundJobReliabilityOptions> reliabilityOptions) => Results.Ok(new
{
    reliability = new
    {
        maxRetryAttempts = Math.Max(1, reliabilityOptions.Value.MaxRetryAttempts),
        baseDelayMilliseconds = Math.Max(25, reliabilityOptions.Value.BaseDelayMilliseconds),
        alertConsecutiveFailureThreshold = Math.Max(1, reliabilityOptions.Value.AlertConsecutiveFailureThreshold)
    },
    metrics = backgroundJobHealthTracker.GetSnapshot()
})).AllowAnonymous();
app.MapGet("/health/scaling", () => Results.Ok(new
{
    deployment = new
    {
        mode = deploymentTopology.Mode,
        customerCode = deploymentTopology.CustomerCode,
        customerDomain = deploymentTopology.CustomerDomain,
        customerDatabaseName = deploymentTopology.CustomerDatabaseName,
        scalingEnabled = deploymentTopology.ScalingEnabled,
        minReplicas = deploymentTopology.MinReplicas,
        maxReplicas = deploymentTopology.MaxReplicas,
        source = deploymentTopology.Source
    },
    tenantIsolation = new
    {
        enabled = tenantIsolation.Enabled,
        mode = tenantIsolation.Mode,
        tenantCode = tenantIsolation.TenantCode,
        tenantName = tenantIsolation.TenantName,
        tenantDomain = tenantIsolation.TenantDomain,
        tenantDatabaseName = tenantIsolation.TenantDatabaseName,
        configPath = string.IsNullOrWhiteSpace(tenantIsolation.TenantConfigPath) ? null : tenantIsolation.TenantConfigPath,
        isolationStrategy = tenantIsolation.IsolationStrategy,
        source = tenantIsolation.Source
    },
    autoScalingEnabled,
    minReplicas = autoScalingMinReplicas,
    maxReplicas = autoScalingMaxReplicas,
    targetCpuUtilizationPercent = autoScalingTargetCpuPercent,
    targetMemoryUtilizationPercent = autoScalingTargetMemoryPercent,
    scaleOutCooldownSeconds = autoScalingScaleOutCooldownSeconds,
    scaleInCooldownSeconds = autoScalingScaleInCooldownSeconds,
    threadPoolMinWorkerThreads = hostMinWorkerThreads,
    threadPoolMinCompletionPortThreads = hostMinCompletionPortThreads,
    maxConcurrentConnections = hostMaxConcurrentConnections,
    maxConcurrentUpgradedConnections = hostMaxConcurrentUpgradedConnections,
    http2MaxStreamsPerConnection = networkHttp2MaxStreamsPerConnection,
    outboundMaxConnectionsPerServer = networkOutboundMaxConnectionsPerServer
})).AllowAnonymous();

app.Run();
