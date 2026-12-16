using Arbor.Photino;

namespace Arbor.SvgChessDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = new ArborWindow("Arbor SVG Chess", 900, 700, Page.Html);
        _ = new ChessApp(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run(); // on macOS the process ends inside this call
    }
}
