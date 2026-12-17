namespace Dendron;

public static class DendronRuntime
{
    /// <summary>The JavaScript runtime a host must inject into every page.</summary>
    public static string Script { get; } = Load();

    private static string Load()
    {
        using var stream = typeof(DendronRuntime).Assembly.GetManifestResourceStream("dendron.js")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
