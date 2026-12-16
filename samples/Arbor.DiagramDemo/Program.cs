using Arbor.Samples;

namespace Arbor.DiagramDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = SampleWindow.Create(args, "Arbor Diagram", 1000, 700, PageFiles.Extract(typeof(Program).Assembly));
        var editor = new Editor(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        if (args.Contains("--measure")) _ = new Measure(app, editor);
        app.Run(); // with Photino on macOS, the process ends inside this call
    }
}
