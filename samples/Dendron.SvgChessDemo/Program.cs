using Dendron.Samples;

namespace Dendron.SvgChessDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        SampleWindow.CheckOptions(args, "--selftest");
        // Spike: DENDRON_SCHEME=1 serves the page from memory as dendron://app/.
        IDendronWindow app = Environment.GetEnvironmentVariable("DENDRON_SCHEME") is not null
            ? SchemeWindow(args)
            : SampleWindow.Create(args, "Dendron SVG Chess", 900, 700, PageFiles.Extract(typeof(Program).Assembly));
        _ = new ChessApp(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run();
    }

    private static IDendronWindow SchemeWindow(string[] args)
    {
        var page = PageContent.FromEmbedded(typeof(Program).Assembly);
        var devTools = args.Contains("--devtools");
        if (OperatingSystem.IsMacOS()) return new Dendron.WkWebView.DendronWindow("Dendron SVG Chess", 900, 700, page, devTools, false);
        if (OperatingSystem.IsWindows()) return new Dendron.WebView2.DendronWindow("Dendron SVG Chess", 900, 700, page, devTools, false);
        throw new PlatformNotSupportedException();
    }
}
