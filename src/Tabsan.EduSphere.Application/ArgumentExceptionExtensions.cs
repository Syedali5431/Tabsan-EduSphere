namespace Tabsan.EduSphere.Application;

public static class ArgumentExceptionExtensions
{
    /// <summary>The message as written, without the " (Parameter 'x')" that ArgumentException adds (domain messages are
    /// shown to people as they are).</summary>
    public static string Plain(this Exception ex)
    {
        var message = ex.Message;
        var cut = ex is not ArgumentException { ParamName: { } name } ? -1 : message.LastIndexOf($" (Parameter '{name}')", StringComparison.Ordinal);
        return cut > 0 ? message[..cut] : message;
    }
}
