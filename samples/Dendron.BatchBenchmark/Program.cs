using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dendron.Samples;

namespace Dendron.BatchBenchmark;

/// <summary>
/// Phase 5: is batching worth it? Sends the same N text commands in different ways and
/// reports the median time until the page has applied them all, and how often the changes
/// landed in more than one animation frame (so a half-updated screen could be painted).
/// The batched variants are built on raw script access, so Dendron.Core is unchanged.
/// </summary>
internal static class Program
{
    private static readonly int[] Sizes = [1, 5, 20, 100, 1000];
    private const int Runs = 100;

    [STAThread]
    private static void Main(string[] args)
    {
        SampleWindow.CheckOptions(args);
        var spans = string.Concat(Enumerable.Range(0, Sizes.Max()).Select(i => $"<span id=\"c{i}\">.</span> "));
        var app = SampleWindow.Create(args, "Dendron batching benchmark", 900, 600, $"<body style=\"font:10px monospace\">{spans}</body>");
        app.Ui.Error += error => Console.WriteLine(error);
        app.Ui.Ready += () => _ = Task.Run(async () =>
        {
            try { await MeasureAsync(app); }
            catch (Exception ex) { Console.WriteLine(ex); Environment.ExitCode = 1; }
            Environment.Exit(Environment.ExitCode);
        });
        app.Run();
    }

    // Counts animation frames, and notes in which of them the DOM changed.
    private const string Probe = """
        window.probe = { frame: 0, dirty: new Set() };
        (function tick() { probe.frame++; requestAnimationFrame(tick); })();
        new MutationObserver(() => probe.dirty.add(probe.frame))
          .observe(document.body, { subtree: true, childList: true });
        """;

    private static async Task MeasureAsync(IDendronWindow app)
    {
        var host = app.Host;
        await host.ExecuteScriptAsync(Probe);
        await Task.Delay(1000); // let the window settle

        Console.WriteLine($"{RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}, median of {Runs} runs, {app.GetType().Namespace}");
        Console.WriteLine($"{"commands",8}  {"strategy",-28}{"caller ms",10}{"applied ms",12}{"split",8}");

        // Commands queued on the C# side, sent later as one script.
        var auto = new Coalescer(host, () => Task.Run(() => { }));
        var timed = new Coalescer(host, () => Task.Delay(16));
        var run = 0;
        foreach (var size in Sizes)
        {
            Func<string, Task> Queued(Coalescer queue) => value =>
            {
                for (var i = 0; i < size; i++) queue.Add(Command(i, value));
                return Task.CompletedTask;
            };

            var strategies = new (string Name, Func<string, Task> Send)[]
            {
                ("Dom API, one per command", value =>
                {
                    for (var i = 0; i < size; i++) app.Ui[$"#c{i}"].Text = value;
                    return Task.CompletedTask;
                }),
                ("batch: one script", value => host.ExecuteScriptAsync(Batch(size, value, "[{0}].forEach(dendron.apply)"))),
                ("batch: applied on next frame", value => host.ExecuteScriptAsync(
                    Batch(size, value, "requestAnimationFrame(() => [{0}].forEach(dendron.apply))"))),
                ("queue: flush when idle", Queued(auto)),
                ("queue: flush every 16 ms", Queued(timed)),
            };

            foreach (var (name, send) in strategies)
            {
                List<double> caller = [], applied = [], frames = [];
                var scriptsBefore = auto.Scripts;
                for (var i = 0; i < Runs; i++)
                {
                    await host.EvaluateScriptAsync<object>("probe.dirty.clear(); null");
                    var value = (++run % 10).ToString();

                    var clock = Stopwatch.StartNew();
                    await send(value);
                    caller.Add(clock.Elapsed.TotalMilliseconds);

                    // A read must not overtake queued commands.
                    if (name.Contains("idle")) await auto.Flushed;
                    if (name.Contains("16 ms")) await timed.Flushed;

                    // A read queues behind the commands; wait a frame too for the deferred variant.
                    if (name.EndsWith("frame"))
                        await host.EvaluateScriptAsync<object>("new Promise(done => requestAnimationFrame(() => done(null)))");
                    else
                        await host.EvaluateScriptAsync<object>("null");
                    applied.Add(clock.Elapsed.TotalMilliseconds);

                    await Task.Delay(40);
                    frames.Add(await host.EvaluateScriptAsync<int>("probe.dirty.size"));
                }
                Console.WriteLine($"{size,8}  {name,-28}{Median(caller),10:F2}{Median(applied),12:F2}{frames.Count(f => f > 1) / (double)Runs,8:P0}" +
                    (name.Contains("idle") ? $"   ({(auto.Scripts - scriptsBefore) / (double)Runs:F1} scripts per run)" : ""));
            }
        }
        Console.WriteLine($"animation frames seen: {await host.EvaluateScriptAsync<int>("probe.frame")}");
    }

    private static string Command(int i, string value) =>
        JsonSerializer.Serialize(new { op = "text", selector = $"#c{i}", value });

    private static string Batch(int size, string value, string wrapper) =>
        wrapper.Replace("{0}", string.Join(',', Enumerable.Range(0, size).Select(i => Command(i, value))));

    private static double Median(List<double> values) => values.Order().ElementAt(values.Count / 2);
}
