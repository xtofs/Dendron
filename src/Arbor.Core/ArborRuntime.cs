namespace Arbor;

public static class ArborRuntime
{
    /// <summary>The JavaScript runtime a host must inject into every page.</summary>
    public static string Script { get; } = Load();

    private static string Load()
    {
        using var stream = typeof(ArborRuntime).Assembly.GetManifestResourceStream("arbor.js")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
