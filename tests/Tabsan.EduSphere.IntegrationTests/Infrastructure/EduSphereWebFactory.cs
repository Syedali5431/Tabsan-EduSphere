using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Modules;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.IntegrationTests.Infrastructure;

/// <summary>
/// Shared WebApplicationFactory that targets a dedicated LocalDB integration-test
/// database (<c>TabsanEduSphere_IntegrationTests</c>).
/// The database is dropped and recreated via EF migrations on first use, ensuring
/// a clean, reproducible baseline. All background hosted services are removed to
/// prevent interference with the isolated test database.
/// </summary>
public sealed class EduSphereWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ConnectionOverrideEnvVar = "EDUSPHERE_TEST_SQL_CONNECTION";

    /// <summary>
    /// Dedicated database name — separate from the development database so tests
    /// never touch real data.
    /// </summary>
    private const string TestDbName = "TabsanEduSphere_IntegrationTests";

    private static readonly string TestConnectionString = ResolveTestConnectionString();

    private static readonly string TestDatabaseName = ResolveTestDatabaseName(TestConnectionString);

    public EduSphereWebFactory()
    {
        var sharedEnvironmentsFile = TryResolveSharedEnvironmentsFile();
        if (!string.IsNullOrWhiteSpace(sharedEnvironmentsFile))
        {
            Environment.SetEnvironmentVariable("EDUSPHERE_ENVIRONMENTS_FILE", sharedEnvironmentsFile);
        }

        // The API's start-up check (and its seeding) must use the test database too. Without this it uses the machine's
        // environment profile: on a CI runner the "CI/CD" profile, whose sa password is not the runner's, so start-up
        // skips seeding and every test fails; on a developer machine their own SQL Express database.
        Environment.SetEnvironmentVariable("EDUSPHERE_DB_CONNECTION", TestConnectionString);
    }

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        // Use a named system Mutex to prevent parallel test worker processes from
        // racing to drop/create the same LocalDB database simultaneously.
        // Run on a dedicated thread so WaitOne and ReleaseMutex stay on the same thread.
        await Task.Factory.StartNew(async () =>
        {
            using var mutex = new Mutex(false, "Global\\TabsanEduSphereTestDb");
            mutex.WaitOne(TimeSpan.FromSeconds(60));
            try
            {
                ForceDropDatabaseSync();
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();

        // Most integration suites exercise the app as a fully licensed deployment.
        // Activate every module in the shared baseline so auth/role checks are not
        // masked by module-license middleware unless a test opts out explicitly.
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var moduleStatuses = await db.ModuleStatuses.ToListAsync();
        foreach (var status in moduleStatuses.Where(status => !status.IsActive))
        {
            status.Activate(Guid.Empty, "manual");
        }

        await db.SaveChangesAsync();
    }

    public new async Task DisposeAsync()
    {
        // Drop the test database after the full test run so nothing persists — except when it was seeded for a load run
        // (Plan M14.2, ExamDayLoadSeed); the next test run drops it at start-up.
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EDUSPHERE_LOAD_SEED_FILE")))
            await ForceDropDatabaseAsync();
        await base.DisposeAsync();
    }

    /// <summary>
    /// Drops the integration-test database unconditionally, closing all existing
    /// connections first (SET SINGLE_USER WITH ROLLBACK IMMEDIATE).
    /// Uses the master database connection so the target DB need not exist.
    /// </summary>
    private static async Task ForceDropDatabaseAsync()
    {
        var masterConn = BuildMasterConnectionString(TestConnectionString);

        await using var conn = new SqlConnection(masterConn);
        await conn.OpenAsync();

        var sql = $"""
            IF DB_ID('{TestDatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{TestDatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{TestDatabaseName}];
            END
            """;

        await using var cmd = new SqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void ForceDropDatabaseSync()
    {
        var masterConn = BuildMasterConnectionString(TestConnectionString);

        using var conn = new SqlConnection(masterConn);
        conn.Open();

        var sql = $"""
            IF DB_ID('{TestDatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{TestDatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{TestDatabaseName}];
            END
            """;

        using var cmd = new SqlCommand(sql, conn);
        cmd.ExecuteNonQuery();
    }

    // ── WebApplicationFactory override ─────────────────────────────────────────

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            var sharedEnvironmentsFile = TryResolveSharedEnvironmentsFile();
            if (!string.IsNullOrWhiteSpace(sharedEnvironmentsFile))
            {
                Environment.SetEnvironmentVariable("EDUSPHERE_ENVIRONMENTS_FILE", sharedEnvironmentsFile);
                config.AddJsonFile(sharedEnvironmentsFile, optional: true, reloadOnChange: false);
            }

            // Plan M4.3: tests keep their Web Push (VAPID) keys in a temp folder, never in the developer's profile.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WebPush:KeyFile"] = Path.Combine(Path.GetTempPath(), "edusphere-integration-tests", "vapid-keys.json"),
                // Plan M5: LTI platform address and signing keys for the tests.
                ["Lti:PlatformUrl"] = "https://platform.test",
                ["Lti:KeyFile"] = Path.Combine(Path.GetTempPath(), "edusphere-integration-tests", "lti-platform-keys.json"),
                ["AuthSecurity:Sso:SpCertificateFile"] = Path.Combine(Path.GetTempPath(), "edusphere-integration-tests", "saml-sp-certificate.json"),
                // Plan M9: Copyleaks webhooks need a public https API address.
                ["Similarity:PublicApiBaseUrl"] = "https://api.example.test",
                // Plan M13: extracted SCORM packages go to a temp folder.
                ["Scorm:StoragePath"] = Path.Combine(Path.GetTempPath(), "edusphere-integration-tests", "scorm")
            });
        });

        builder.ConfigureServices(services =>
        {
            // Swap out the production DbContext options for the test database.
            var dbOpts = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (dbOpts is not null)
                services.Remove(dbOpts);

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseSqlServer(
                    TestConnectionString,
                    sql => sql.MigrationsAssembly("Tabsan.EduSphere.Infrastructure")));

            // Remove all background hosted services (LicenseCheckWorker, AttendanceAlertJob, etc.)
            // so they do not interfere with the isolated test database.
            var hosted = services
                .Where(d => d.ServiceType == typeof(IHostedService))
                .ToList();
            foreach (var d in hosted)
                services.Remove(d);

            // Plan M1: SSO tests swap in a stub identity provider through this switch.
            services.AddSingleton<SwitchableOidcClient>();
            services.Replace(ServiceDescriptor.Transient<IOidcClient>(sp => sp.GetRequiredService<SwitchableOidcClient>()));
            services.AddSingleton<SwitchableSamlClient>();
            services.Replace(ServiceDescriptor.Transient<ISamlClient>(sp => sp.GetRequiredService<SwitchableSamlClient>()));
            services.AddSingleton<SwitchableWebPushSender>();
            services.Replace(ServiceDescriptor.Transient<Tabsan.EduSphere.Application.Interfaces.IWebPushSender>(sp => sp.GetRequiredService<SwitchableWebPushSender>()));
            // Plan M9: Copyleaks is never called; tests read the recorded scans.
            services.AddSingleton<SwitchableCopyleaksClient>();
            services.Replace(ServiceDescriptor.Transient<Tabsan.EduSphere.Application.Similarity.ICopyleaksClient>(sp => sp.GetRequiredService<SwitchableCopyleaksClient>()));
            // Plan M10: stand-in BigBlueButton and Zoom (registered last, so they win over the real providers).
            services.AddSingleton<StandInBigBlueButton>();
            services.AddSingleton<StandInZoom>();
            services.AddTransient<Tabsan.EduSphere.Application.LiveClasses.IConferenceProvider>(sp => sp.GetRequiredService<StandInBigBlueButton>());
            services.AddTransient<Tabsan.EduSphere.Application.LiveClasses.IConferenceProvider>(sp => sp.GetRequiredService<StandInZoom>());
            // Microsoft Teams link: a stand-in Microsoft Graph.
            services.AddSingleton<StandInTeamsGraph>();
            services.AddSingleton<Tabsan.EduSphere.Application.Teams.ITeamsGraph>(sp => sp.GetRequiredService<StandInTeamsGraph>());
        });
    }

    private static string? TryResolveSharedEnvironmentsFile()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "src", "environments.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        return null;
    }

    private static string ResolveTestConnectionString()
    {
        var overrideConnection = Environment.GetEnvironmentVariable(ConnectionOverrideEnvVar);
        if (!string.IsNullOrWhiteSpace(overrideConnection))
            return overrideConnection;

        return $@"Server=(localdb)\mssqllocaldb;Database={TestDbName};Trusted_Connection=True;MultipleActiveResultSets=true";
    }

    private static string ResolveTestDatabaseName(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        return string.IsNullOrWhiteSpace(builder.InitialCatalog)
            ? TestDbName
            : builder.InitialCatalog;
    }

    private static string BuildMasterConnectionString(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        };

        return builder.ConnectionString;
    }
}
