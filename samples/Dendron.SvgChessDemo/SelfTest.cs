namespace Dendron.SvgChessDemo;

/// <summary>`--selftest`: clicks through a short game in the real window, checks the DOM and closes.</summary>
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
            await Expect("svg elements are in the SVG namespace", "$('#e2').namespaceURI", "http://www.w3.org/2000/svg");
            await Expect("64 squares, 32 pieces", "count('.square') + ',' + count('.piece')", "64,32");
            await Expect("status", "$('#status').textContent", "White to move");

            // Synthetic clicks skip hit testing, so check separately that pieces don't block it.
            await Expect("a click on a piece reaches its square",
                "(r => document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2).id)($('#e2').getBoundingClientRect())", "e2");

            await Expect("pieces refer to the sprite sheet", "count('.piece use[href^=\"pieces.svg#\"]')", "32");
            await Expect("page served as dendron://app/", "location.origin", "dendron://app");
            await Expect("a separate file can be fetched", "(x => (x.open('GET', 'pieces.svg', false), x.send(), x.status))(new XMLHttpRequest())", "200");
            await Expect("a missing file is a 404", "(x => (x.open('GET', 'missing.svg', false), x.send(), x.status))(new XMLHttpRequest())", "404");
            // A reference that does not resolve draws nothing and has an empty box.
            await Expect("the sprites are drawn", "[...document.querySelectorAll('.piece use')].every(u => u.getBBox().width > 0)", "true");
            await Expect("board drawn by a pattern", "$('#board > svg > rect').getAttribute('fill')", "url(#board-squares)");
            await Expect("stylesheet loaded from app.css", "getComputedStyle($('#e2')).fill", "rgba(0, 0, 0, 0)");

            await Click("e2");
            await Expect("selection class", "$('#e2').classList.contains('selected') + ',' + count('.selected')", "true,2");
            await Expect("selected fill", "getComputedStyle($('#e2')).fill", "rgb(246, 246, 105)");

            var pawn = await Eval("at(52)"); // e2
            await Click("e4");
            await Expect("move via transform", $"$('#{pawn}').getAttribute('transform')", "translate(400 400)");
            await Expect("selection cleared", "count('.selected')", "0");
            await Expect("turn passes", "$('#status').textContent", "Black to move");

            await Click("d7");
            await Click("d5");
            var black = await Eval("at(27)"); // d5
            await Click("e4");
            await Click("d5");
            await Expect("captured piece is hidden", $"getComputedStyle($('#{black}')).display", "none");
            await Expect("move list", "count('#moves li')", "2");

            await Do("document.querySelector('#new-game').click()");
            await Expect("new game re-renders", "count('.piece') + ',' + count('#moves li')", "32,0");
            await Click("g1");
            await Expect("handlers survive re-render", "count('.selected')", "2");

            // innerHTML on a node inside the SVG must parse as SVG, not HTML.
            _app.Ui["#piece0"].SetHtml($"""<circle id="dot" cx="50" cy="50" r="10"/>""");
            await Expect("Html inside <svg>", "$('#dot').namespaceURI", "http://www.w3.org/2000/svg");

            string errors;
            lock (_errors) errors = string.Join("; ", _errors);
            Check("no errors", errors, "");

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

    private const string Helpers =
        "const $ = s => document.querySelector(s), count = s => document.querySelectorAll(s).length," +
        " at = n => [...document.querySelectorAll('.piece')].find(p => p.getAttribute('transform') === `translate(${n % 8 * 100} ${Math.floor(n / 8) * 100})`).id;";

    private async Task<string?> Eval(string expression) =>
        await _app.Host.EvaluateScriptAsync<string>($"{{ {Helpers} String({expression}) }}");

    // Runs a script, then gives the event -> C# -> command round trip time to finish.
    private async Task Do(string script)
    {
        await _app.Host.EvaluateScriptAsync<object>($"{script}; null");
        await Task.Delay(200);
    }

    private Task Click(string square) =>
        Do($"document.querySelector('#{square}').dispatchEvent(new MouseEvent('click', {{bubbles: true}}))");

    private async Task Expect(string name, string expression, string expected)
    {
        // Retries for a few seconds: a slow machine (a CI runner) may not have laid out or updated the page yet.
        string? actual = null;
        for (var attempt = 0; attempt < 100; attempt++)
        {
            await Task.Delay(50);
            try { actual = await Eval(expression); }
            catch (InvalidOperationException ex) { actual = ex.Message; } // the page is not ready for this yet
            if (actual == expected) break;
        }
        Check(name, actual, expected);
    }

    private void Check(string name, string? actual, string? expected)
    {
        var ok = actual == expected;
        if (!ok) _failures++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(ok ? "" : $": expected '{expected}', got '{actual}'")}");
    }
}
