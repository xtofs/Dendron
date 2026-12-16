namespace Arbor.Samples;

internal static class SampleWindow
{
    /// <summary>The native host on macOS and Windows; Photino elsewhere, or with `--photino`.</summary>
    public static IArborWindow Create(string[] args, string title, int width, int height, string html)
    {
        if (!args.Contains("--photino"))
        {
            if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, html);
            if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, html);
        }

        return new Arbor.Photino.ArborWindow(title, width, height, html);
    }
}
