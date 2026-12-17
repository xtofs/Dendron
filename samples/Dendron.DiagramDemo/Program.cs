using Dendron.Samples;

namespace Dendron.DiagramDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        SampleWindow.CheckOptions(args, "--selftest", "--measure");
        var app = SampleWindow.Create(args, "Dendron Diagram", 1000, 700, PageFiles.Extract(typeof(Program).Assembly));
        var editor = new Editor(app.Ui);

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        if (args.Contains("--measure")) _ = new Measure(app, editor);
        app.Run();
    }
}
