using Arbor.Samples;

namespace Arbor.SvgChessDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = SampleWindow.Create(args, "Arbor SVG Chess", 900, 700, PageFiles.Extract(typeof(Program).Assembly));
        _ = new ChessApp(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run(); // with Photino on macOS, the process ends inside this call
    }
}
