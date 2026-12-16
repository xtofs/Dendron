namespace Arbor.Samples;

internal static class SampleWindow
{
    /// <summary>The native host on macOS and Windows; Photino elsewhere, or with `--photino`.
    /// `--devtools` lets the page be inspected.</summary>
    public static IArborWindow Create(string[] args, string title, int width, int height, FileInfo page)
    {
        var devTools = args.Contains("--devtools");
        if (!args.Contains("--photino"))
        {
            if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, page, devTools);
            if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, page, devTools);
        }

        return new Arbor.Photino.ArborWindow(title, width, height, page, devTools);
    }

    public static IArborWindow Create(string[] args, string title, int width, int height, string html)
    {
        var devTools = args.Contains("--devtools");
        if (!args.Contains("--photino"))
        {
            if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, html, devTools);
            if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, html, devTools);
        }

        return new Arbor.Photino.ArborWindow(title, width, height, html, devTools);
    }
}
