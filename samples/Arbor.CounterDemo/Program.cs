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
        var count = 0;

        void UpdateCount()
        {
            ui["#count"].Text = count.ToString();
            ui["#reset"].Enabled = count != 0;
        }

        ui["#increment"].OnClick += _ => { count++; UpdateCount(); };
        ui["#decrement"].OnClick += _ => { count--; UpdateCount(); };
        ui["#reset"].OnClick += _ => { count = 0; UpdateCount(); };

        ui["#theme"].OnClick += _ => ui["body"].ToggleClass("dark");

        ui["#name"].OnInput += e =>
            ui["#greeting"].Text = string.IsNullOrEmpty(e.Value) ? "" : $"Hello, {e.Value}";
        ui["#name"].OnKeyDown += e => ui["#keydown"].Text = e.Key;
        ui["#name"].OnKeyUp += e => ui["#keyup"].Text = e.Key;

        ui["#details"].OnChange += e =>
        {
            ui["#info"].Hidden = e.Checked != true;
            ui["#info"].Html = $"Running on <b>{WebUtility.HtmlEncode(Environment.OSVersion.ToString())}</b>";
        };

        ui.Ready += () =>
        {
            UpdateCount();
            ui["#status"].Text = "Connected";
        };

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run(); // with Photino on macOS, the process ends inside this call
    }
}
