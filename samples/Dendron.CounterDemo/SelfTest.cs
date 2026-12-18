namespace Dendron.CounterDemo;

/// <summary>
/// `--selftest`: drives the real window with synthetic DOM events, checks the result
/// and closes it. Uses raw script access, which the application itself never does.
/// </summary>
internal sealed class SelfTest
{
    private readonly IDendronWindow _app;
    private readonly List<string> _errors = [];
    private int _failures;

    public SelfTest(IDendronWindow app)
    {
        _app = app;
        Console.WriteLine($"host {app.GetType().FullName}");
        app.Ui.Error += message => { lock (_errors) _errors.Add(message.ToString()); };
        app.Ui.Ready += () => _ = Task.Run(RunAsync);
        _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ => { Console.WriteLine("FAIL timeout"); Environment.Exit(1); });
    }

    private async Task RunAsync()
    {
        try
        {
            await Expect("ready: initial text", "text('#status')", "Connected");
            await Expect("stylesheet loaded from app.css", "getComputedStyle($('#count')).fontSize", "56px");
            await Expect("enabled=false", "$('#reset').disabled", "true");

            await Do("$('#increment').click(); $('#increment').click()");
            await Expect("click: two increments", "text('#count')", "2");
            await Expect("enabled=true", "$('#reset').disabled", "false");
            await Expect("AppendHtml adds entries after the first", "[...document.querySelectorAll('#log li')].map(l => l.textContent).join('|').replace(/^Started on \\w+/, 'Started')", "Started|+1 = 1|+1 = 2");
            await Expect("PrependHtml put its entry first", "document.querySelector('#log li:first-child').textContent.startsWith('Started on')", "true");

            await Do("$('#theme').click()");
            await Expect("toggle class on body", "document.body.className", "dark");

            await Do("$('#name').value = 'Ada \"<x>\" ♞'; fire('#name', new Event('input', {bubbles: true}))");
            await Expect("input: value round trip, quotes and unicode", "text('#greeting')", "Hello, Ada \"<x>\" ♞");

            await Do("fire('#name', new KeyboardEvent('keydown', {key: 'a', bubbles: true}))");
            await Do("fire('#name', new KeyboardEvent('keyup', {key: 'b', bubbles: true}))");
            await Expect("keydown", "text('#keydown')", "a");
            await Expect("keyup", "text('#keyup')", "b");

            await Do("$('#details').click()");
            await Expect("change: html and unhide", "$('#info').hidden + ' ' + $('#info b').tagName", "false B");

            Check("getAttribute", await _app.Ui["#name"].GetAttributeAsync("placeholder"), "Your name");
            Check("getAttribute missing", await _app.Ui["#name"].GetAttributeAsync("nope"), null);
            Check("no errors so far", Errors(), "");

            // Values in Html are escaped: the page reads back what went in, and nothing else gets in.
            const string hostile = "\"'><img src=x> &amp; </p> é 😀";
            _app.Ui["#greeting"].SetHtml($"""<b title="{hostile}" data-v='{hostile}'>{hostile}</b>""");
            await Expect("Html escapes text", "text('#greeting b')", hostile);
            await Expect("Html escapes quoted attributes", "$('#greeting b').title + $('#greeting b').dataset.v", hostile + hostile);
            await Expect("nothing got in", "document.querySelectorAll('img').length", "0");

            _app.Ui["#missing"].Text = "x";
            await Task.Delay(200);
            Check("missing selector is reported", Errors(), "NoMatch [text '#missing']: No element matches '#missing'");

            await ProtocolEdgeCases();

            Console.WriteLine(_failures == 0 ? "PASS" : $"FAIL ({_failures})");
            Environment.ExitCode = _failures == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FAIL {ex}");
            Environment.ExitCode = 1;
        }
        Environment.Exit(Environment.ExitCode);
    }

    // Each of these was a real failure or host-specific behaviour before protocol version 1.
    private async Task ProtocolEdgeCases()
    {
        var ui = _app.Ui;
        var seen = new List<string>();
        lock (_errors) _errors.Clear();

        ui["##bad"].OnClick += _ => { };
        ui["#status"].OnClick += _ => throw new InvalidOperationException("boom");
        ui["#status"].OnClick += _ => seen.Add("second handler");
        await Task.Delay(200);

        await Do("$('#status').click()");
        Check("a throwing handler does not stop the next", string.Join(",", seen), "second handler");
        Check("invalid selector and handler failure are reported",
            string.Join(",", Codes()), "InvalidSelector,HandlerFailed");

        ui["#numbered"].OnClick += e => seen.Add($"li value={e.Value ?? "null"}");
        await Do("document.body.insertAdjacentHTML('beforeend', '<ul><li id=numbered>x</li></ul>'); $('#numbered').click()");
        Check("click on an element with a numeric value", seen[^1], "li value=null");

        Check("read of a missing element", await ReadError("#missing"), "NoMatch");
        Check("read with an invalid selector", await ReadError("##bad"), "InvalidSelector");
    }

    private async Task<string> ReadError(string selector)
    {
        try
        {
            await _app.Ui[selector].GetAttributeAsync("id");
            return "no error";
        }
        catch (DomException ex)
        {
            return ex.Error.Code.ToString();
        }
    }

    private string[] Codes() { lock (_errors) return [.. _errors.Select(e => e.Split(' ', ':')[0])]; }

    private string Errors() { lock (_errors) return string.Join("; ", _errors); }

    private const string Helpers =
        "const $ = s => document.querySelector(s), text = s => $(s).textContent, fire = (s, e) => $(s).dispatchEvent(e);";

    // Runs a script, then gives the event -> C# -> command round trip time to finish.
    private async Task Do(string script)
    {
        await _app.Host.EvaluateScriptAsync<object>($"{{ {Helpers} {script}; }} null");
        await Task.Delay(200);
    }

    private async Task Expect(string name, string expression, string expected)
    {
        await Task.Delay(100);
        Check(name, await _app.Host.EvaluateScriptAsync<string>($"{{ {Helpers} String({expression}) }}"), expected);
    }

    private void Check(string name, string? actual, string? expected)
    {
        var ok = actual == expected;
        if (!ok) _failures++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(ok ? "" : $": expected '{expected}', got '{actual}'")}");
    }
}
