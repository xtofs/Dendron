namespace Arbor.Samples;

internal static class SampleWindow
{
    /// <summary>The native host on macOS; Photino elsewhere, or with `--photino`.</summary>
    public static IArborWindow Create(string[] args, string title, int width, int height, string html) =>
        OperatingSystem.IsMacOS() && !args.Contains("--photino")
            ? new Arbor.WkWebView.ArborWindow(title, width, height, html)
            : new Arbor.Photino.ArborWindow(title, width, height, html);
}
