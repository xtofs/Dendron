using System.Net;
using Arbor;
using Arbor.Samples;

namespace Arbor.CounterDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = SampleWindow.Create(args, "Arbor Counter", 520, 520, PageFiles.Extract(typeof(Program).Assembly));
        var ui = app.Ui;
        var page = ui.Page(); // generated from index.html
        var count = 0;

        void UpdateCount()
        {
            page.Count.Text = count.ToString();
            page.Reset.Enabled = count != 0;
        }

        page.Increment.OnClick += _ => { count++; UpdateCount(); };
        page.Decrement.OnClick += _ => { count--; UpdateCount(); };
        page.Reset.OnClick += _ => { count = 0; UpdateCount(); };

        page.Theme.OnClick += _ => ui["body"].ToggleClass("dark");

        page.Name.OnInput += e =>
            page.Greeting.Text = string.IsNullOrEmpty(e.Value) ? "" : $"Hello, {e.Value}";
        page.Name.OnKeyDown += e => page.Keydown.Text = e.Key;
        page.Name.OnKeyUp += e => page.Keyup.Text = e.Key;

        page.Details.OnChange += e =>
        {
            page.Info.Hidden = e.Checked != true;
            page.Info.Html = $"Running on <b>{WebUtility.HtmlEncode(Environment.OSVersion.ToString())}</b>";
        };

        ui.Ready += () =>
        {
            UpdateCount();
            page.Status.Text = "Connected";
        };

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run();
    }
}
