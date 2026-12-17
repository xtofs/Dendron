using Dendron.Samples;

namespace Dendron.SvgChessDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        SampleWindow.CheckOptions(args, "--selftest");
        var app = SampleWindow.Create(args, "Dendron SVG Chess", 900, 700, PageFiles.Extract(typeof(Program).Assembly));
        _ = new ChessApp(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run();
    }
}
