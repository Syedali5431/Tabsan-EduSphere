namespace Tabsan.EduSphere.Domain.Common;

/// <summary>Trims and checks texts people enter; the messages are shown to them.</summary>
public static class DomainText
{
    public static string Required(string? value, int max, string what)
    {
        var t = (value ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException($"{what} is required.");
        if (t.Length > max) throw new ArgumentException($"{what} can be up to {max} characters.");
        return t;
    }

    public static string? Optional(string? value, int max, string what)
    {
        var t = (value ?? "").Trim();
        if (t.Length > max) throw new ArgumentException($"{what} can be up to {max} characters.");
        return t.Length == 0 ? null : t;
    }
}
