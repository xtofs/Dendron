namespace Dendron.Hosting;

/// <summary>
/// One line of text that remembers where the window was, compiled into each host. What the
/// line says is up to the host: macOS keeps AppKit's own string, Windows "x y w h maximized".
/// Best effort: a file that cannot be read or written is treated as absent.
/// </summary>
internal static class WindowState
{
    // One window per process, so one file per application, under the application's folder in the local application data.
    private static string Path => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
        System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Dendron",
        "window.txt");

    public static string? Load()
    {
        try
        {
            return File.Exists(Path) ? File.ReadAllText(Path).Trim() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Save(string state)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, state);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Dendron: window position not saved: {ex.Message}");
        }
    }
}
