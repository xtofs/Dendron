using Dendron.Samples;

namespace Dendron.SvgChessDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        SampleWindow.CheckOptions(args, "--selftest");
        // Spike: DENDRON_SCHEME=1 serves the page from memory as dendron://app/ (macOS only so far).
        IDendronWindow app = Environment.GetEnvironmentVariable("DENDRON_SCHEME") is not null && OperatingSystem.IsMacOS()
            ? new Dendron.WkWebView.DendronWindow("Dendron SVG Chess", 900, 700, PageContent.FromEmbedded(typeof(Program).Assembly), args.Contains("--devtools"), false)
            : SampleWindow.Create(args, "Dendron SVG Chess", 900, 700, PageFiles.Extract(typeof(Program).Assembly));
        _ = new ChessApp(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run();
    }
}
