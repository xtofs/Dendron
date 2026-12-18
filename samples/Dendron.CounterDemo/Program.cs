using Dendron;
using Dendron.Samples;

namespace Dendron.CounterDemo;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        SampleWindow.CheckOptions(args, "--selftest");
        var app = SampleWindow.Create(args, "Dendron Counter", 520, 520, typeof(Program).Assembly);
        var ui = app.Ui;
        var count = 0;

        void UpdateCount()
        {
            ui["#count"].Text = count.ToString();
            ui["#reset"].Enabled = count != 0;
        }

        // The log only grows: AppendHtml adds to it and leaves the entries that are there.
        ui["#increment"].OnClick += _ => { count++; UpdateCount(); ui["#log"].AppendHtml($"<li>+1 = {count}</li>"); };
        ui["#decrement"].OnClick += _ => { count--; UpdateCount(); ui["#log"].AppendHtml($"<li>-1 = {count}</li>"); };
        ui["#reset"].OnClick += _ => { count = 0; UpdateCount(); ui["#log"].AppendHtml($"<li>reset</li>"); };

        ui["#theme"].OnClick += _ => ui["body"].ToggleClass("dark");

        ui["#name"].OnInput += e =>
            ui["#greeting"].Text = string.IsNullOrEmpty(e.Value) ? "" : $"Hello, {e.Value}";
        ui["#name"].OnKeyDown += e => ui["#keydown"].Text = e.Key;
        ui["#name"].OnKeyUp += e => ui["#keyup"].Text = e.Key;

        ui["#details"].OnChange += e =>
        {
            ui["#info"].Hidden = e.Checked != true;
            ui["#info"].SetHtml($"Running on <b>{Environment.OSVersion}</b>");
        };

        ui.Ready += () =>
        {
            UpdateCount();
            ui["#status"].Text = "Connected";
            ui["#log"].PrependHtml($"<li>Started on {Environment.OSVersion.Platform}</li>"); // the first entry, before any other
        };

        if (args.Contains("--selftest")) _ = new SelfTest(app);
        app.Run();
    }
}
