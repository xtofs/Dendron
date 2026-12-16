namespace Arbor.Samples;

internal static class SampleWindow
{
    /// <summary>The native host for this system. `--devtools` lets the page be inspected.</summary>
    public static IArborWindow Create(string[] args, string title, int width, int height, FileInfo page)
    {
        var devTools = args.Contains("--devtools");
        if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, page, devTools);
        if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, page, devTools);
        throw Unsupported();
    }

    public static IArborWindow Create(string[] args, string title, int width, int height, string html)
    {
        var devTools = args.Contains("--devtools");
        if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, html, devTools);
        if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, html, devTools);
        throw Unsupported();
    }

    private static PlatformNotSupportedException Unsupported() =>
        new("Arbor has hosts for macOS and Windows only.");
}
