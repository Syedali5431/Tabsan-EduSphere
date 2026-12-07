using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Licensing;
using Tabsan.EduSphere.Infrastructure.Licensing;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>What people are told about the server's licence when they connect or sign in.</summary>
public class LicenseNoticeTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static (LicenseStatusCache Cache, LicenseNoticeReader Reader) World(string env = "Production", bool? enforce = null)
    {
        var cache = new LicenseStatusCache();
        var config = new ConfigurationBuilder().AddInMemoryCollection(enforce is null ? [] : new Dictionary<string, string?> { ["Licensing:EnforceReadOnlyWhenUnlicensed"] = enforce.ToString() }).Build();
        // No validator is registered: a test that needs one finds out what happens when the licence cannot be read.
        return (cache, new LicenseNoticeReader(cache, new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), config, new Env(env), NullLogger<LicenseNoticeReader>.Instance));
    }

    [Fact]
    public async Task AValidLicence_SaysNothing_UntilItsLastMoment()
    {
        var (cache, reader) = World();
        cache.Set(LicenseStatus.Active, DateTime.UtcNow.AddMilliseconds(300), "school.edu");
        Assert.Equal(new LicenseNotice("Active", false, null), await reader.CurrentAsync("school.edu"));
        await Task.Delay(400);
        var expired = await reader.CurrentAsync("school.edu");
        Assert.Equal(("Expired", true), (expired.Status, expired.ReadOnly));
        Assert.Contains("renew", expired.Message);
    }

    [Fact]
    public async Task NoLicence_AndABrokenOne_AreToldApart()
    {
        var (cache, reader) = World();
        cache.Set(LicenseStatus.Invalid, null, missing: true);
        Assert.Contains("get one", (await reader.CurrentAsync("school.edu")).Message);
        cache.Set(LicenseStatus.Invalid, DateTime.UtcNow.AddYears(1), "school.edu");
        Assert.Equal("Invalid", (await reader.CurrentAsync("school.edu")).Status);
        cache.Set(LicenseStatus.Active, null, "school.edu"); // one was uploaded
        Assert.Equal("Active", (await reader.CurrentAsync("school.edu")).Status);
    }

    [Theory]
    [InlineData("Production", "other.edu", "Invalid")]
    [InlineData("Production", "SCHOOL.edu", "Active")]
    [InlineData("Production", "localhost", "Invalid")]
    [InlineData("Development", "localhost", "Active")]
    [InlineData("Development", "other.edu", "Invalid")]
    public async Task ALicence_IsValidOnlyAtItsAddress(string env, string host, string status)
    {
        var (cache, reader) = World(env);
        cache.Set(LicenseStatus.Active, null, "school.edu");
        Assert.Equal(status, (await reader.CurrentAsync(host)).Status);
    }

    [Fact]
    public async Task WithTheSwitchOff_PeopleAreStillTold_ButNotThatNothingCanBeSaved()
    {
        var (cache, reader) = World(enforce: false);
        cache.Set(LicenseStatus.Expired, DateTime.UtcNow.AddDays(-1));
        var notice = await reader.CurrentAsync(null);
        Assert.Equal(("Expired", false), (notice.Status, notice.ReadOnly));
        Assert.NotNull(notice.Message);
    }

    [Fact]
    public async Task WhenTheLicenceCannotBeRead_NobodyIsToldThatItIsWrong()
    {
        var (cache, reader) = World();
        Assert.Equal("Active", (await reader.CurrentAsync("school.edu")).Status);
        cache.Set(LicenseStatus.Expired, DateTime.UtcNow.AddDays(-1));
        cache.Invalidate();
        Assert.Equal("Expired", (await reader.CurrentAsync("school.edu")).Status); // the last known result stands
    }
}
