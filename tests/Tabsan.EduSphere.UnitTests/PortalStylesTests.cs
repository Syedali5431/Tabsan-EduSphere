using System.Text.RegularExpressions;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Guard for a fault found on 2026-11-29: the portal ships Bootstrap 5.1, which has no text-bg-* helpers (they came with
/// 5.2), so badges using them showed white text on no background ("1 high risk" on Students at Risk could not be read).
/// site.css defines the ones the portal uses; every one a view or script uses must be there.
/// </summary>
public class PortalStylesTests
{
    private static readonly string Web = Path.Combine(FindRepoRoot(), "src", "Tabsan.EduSphere.Web");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Tabsan.EduSphere.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [Fact]
    public void EveryTextBgClassThePortalUses_IsDefinedInSiteCss()
    {
        var used = Directory.EnumerateFiles(Path.Combine(Web, "Views"), "*.cshtml", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(Web, "wwwroot", "js"), "*.js", SearchOption.AllDirectories))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\btext-bg-([a-z]+)\b").Select(m => (Class: m.Value, File: Path.GetFileName(f))))
            .ToList();
        Assert.NotEmpty(used);

        var css = File.ReadAllText(Path.Combine(Web, "wwwroot", "css", "site.css"));
        var missing = used.Where(u => !Regex.IsMatch(css, $@"(^|\n)\s*\.{u.Class}\s*\{{")).Select(u => $"{u.Class} ({u.File})").Distinct().ToList();
        Assert.True(missing.Count == 0, "Not defined in site.css (Bootstrap 5.1 has no text-bg-*): " + string.Join(", ", missing));
    }

    [Fact]
    public void ThePortalStillShipsBootstrap51()
    {
        // If Bootstrap is upgraded to 5.2 or later, the text-bg-* rules in site.css can go.
        var bootstrap = File.ReadAllText(Path.Combine(Web, "wwwroot", "lib", "bootstrap", "dist", "css", "bootstrap.min.css"));
        Assert.Matches(new Regex(@"Bootstrap\s+v5\.1\."), bootstrap);
    }
}
