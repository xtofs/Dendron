namespace Dendron.DiagramDemo;

/// <summary>`--selftest`: drives the editor in the real window with synthetic events and closes.</summary>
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
        _ = Task.Delay(TimeSpan.FromSeconds(60)).ContinueWith(_ => { Console.WriteLine("FAIL timeout"); Environment.Exit(1); });
    }

    private async Task RunAsync()
    {
        try
        {
            await Do(IgnoreRealInput);
            await Expect("stylesheet loaded from app.css", "getComputedStyle($('#background')).fill", "rgb(250, 250, 250)");
            await Expect("nothing selected", "[$('#properties').hidden, $('#delete').disabled, $('#connect').disabled]", "true,true,true");

            await Click("#add-rectangle");
            await Click("#add-ellipse");
            await Expect("two shapes, the new one selected", "[count('.shape'), $('.selected').id]", "2,shape2");
            await Expect("shapes are SVG", "$('#body2').namespaceURI + ' ' + $('#body2').tagName", "http://www.w3.org/2000/svg ellipse");
            await Expect("panel shows the selection", "[$('#label').value, $('#x').value, $('#y').value]", "Ellipse 2,80,80");

            // Synthetic events skip hit testing, so check separately that a press would land.
            await Expect("a press on a shape reaches it",
                "(r => document.elementFromPoint(r.x + 5, r.y + 5).closest('.shape')?.id)($('#body1').getBoundingClientRect())", "shape1");

            await Drag("#body1", 100, 50);
            await Expect("drag moves the shape", "$('#shape1').getAttribute('transform')", "translate(140 90)");
            await Expect("drag selects and updates the panel", "[$('.selected').id, $('#x').value, $('#y').value]", "shape1,140,90");
            await Pointer("pointermove", "body", 500, 500);
            await Expect("no movement after release", "$('#shape1').getAttribute('transform')", "translate(140 90)");

            await Click("#connect");
            await Pointer("pointerdown", "#body2", 0, 0);
            await Pointer("pointerup", "#body2", 0, 0);
            await Expect("connect draws a link", "$('.link').getAttribute('d')", "M 200 125 L 140 115");
            await Expect("connect mode ends", "[$('#connect').classList.contains('active'), $('#hint').textContent]", "false,");
            await Drag("#body2", 100, 100);
            await Expect("the link follows", "$('.link').getAttribute('d')", "M 200 125 L 240 215");

            await Type("label", "A <b> & \"c\"");
            await Expect("label reaches the canvas as text", "[$('#text2').textContent, count('#text2 *')]", "A <b> & \"c\",0");
            await Type("x", "300");
            await Expect("typing x moves shape and link", "[$('#shape2').getAttribute('transform'), $('.link').getAttribute('d')]",
                "translate(300 180),M 200 125 L 360 215");
            await Type("width", "200");
            await Expect("typing width resizes", "[$('#body2').getAttribute('rx'), $('#text2').getAttribute('x'), $('.link').getAttribute('d')]",
                "100,100,M 200 125 L 400 215");
            await Type("x", "-");
            await Expect("half typed number is ignored", "$('#shape2').getAttribute('transform')", "translate(300 180)");
            await Type("colour", "#ff0000");
            await Expect("colour", "$('#body2').getAttribute('fill')", "#ff0000");

            // The inputs now hold typed text; only a live value can replace it.
            await Pointer("pointerdown", "#body1", 0, 0);
            await Pointer("pointerup", "#body1", 0, 0);
            await Expect("panel follows the selection after typing", "[$('#label').value, $('#x').value, $('#width').value]", "Rectangle 1,140,120");

            await Pointer("pointerdown", "#background", 0, 0);
            await Expect("a press on the background deselects", "[count('.selected'), $('#properties').hidden]", "0,true");
            await Pointer("pointerdown", "#body2", 0, 0);
            await Pointer("pointerup", "#body2", 0, 0);
            await Expect("model kept the edits", "[$('#label').value, $('#colour').value]", "A <b> & \"c\",#ff0000");

            await Do("$('#label').focus(); $('#label').dispatchEvent(new KeyboardEvent('keydown', {key: 'Backspace', bubbles: true}))");
            await Expect("Backspace in an input deletes no shape", "count('.shape')", "2");
            await Do("$('#label').blur(); document.body.dispatchEvent(new KeyboardEvent('keydown', {key: 'Delete', bubbles: true}))");
            await Expect("Delete key removes shape and link", "[count('.shape'), count('.link'), $('#properties').hidden]", "1,0,true");

            await Pointer("pointerdown", "#body1", 0, 0);
            await Pointer("pointerup", "#body1", 0, 0);
            await Click("#delete");
            await Expect("Delete button", "[count('.shape'), $('#delete').disabled]", "0,true");

            string errors;
            lock (_errors) errors = string.Join("; ", _errors);
            Check("no errors", errors, "");

            // In the page: a command that fails in a batch does not stop the ones after it.
            using (_app.Ui.Batch())
            {
                _app.Ui["#hint"].Text = "before";
                _app.Ui["#no-such-element"].Text = "x";
                _app.Ui["#hint"].AddClass("after");
            }
            await Expect("a failing command spares the rest of its batch", "[$('#hint').textContent, $('#hint').className]", "before,after");
            for (var attempt = 0; attempt < 100; attempt++) // the report arrives a moment after the commands
            {
                lock (_errors) errors = string.Join("; ", _errors);
                if (errors.Length > 0) break;
                await Task.Delay(50);
            }
            Check("and is reported", errors, "NoMatch [text '#no-such-element']: No element matches '#no-such-element'");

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

    /// <summary>A real mouse over the window, or a key typed into it, would otherwise join in.</summary>
    public const string IgnoreRealInput =
        "for (const type of ['pointerdown', 'pointermove', 'pointerup', 'click', 'keydown'])" +
        " addEventListener(type, e => { if (e.isTrusted) e.stopImmediatePropagation(); }, true)";

    private const string Helpers =
        "const $ = s => document.querySelector(s), count = s => document.querySelectorAll(s).length;";

    private async Task<string?> Eval(string expression) =>
        await _app.Host.EvaluateScriptAsync<string>($"{{ {Helpers} String({expression}) }}");

    // Runs a script, then gives the event -> C# -> command round trip time to finish.
    private async Task Do(string script)
    {
        await _app.Host.EvaluateScriptAsync<object>($"{{ {Helpers} {script}; }} null");
        await Task.Delay(150);
    }

    private Task Click(string selector) => Do($"$('{selector}').click()");

    private Task Pointer(string type, string selector, int x, int y) => Do(
        $"$('{selector}').dispatchEvent(new PointerEvent('{type}', {{bubbles: true, clientX: {x}, clientY: {y}}}))");

    private async Task Drag(string selector, int dx, int dy)
    {
        await Pointer("pointerdown", selector, 10, 10);
        await Pointer("pointermove", "body", 10 + dx / 2, 10 + dy / 2);
        await Pointer("pointermove", "body", 10 + dx, 10 + dy);
        await Pointer("pointerup", "body", 10 + dx, 10 + dy);
    }

    // As typing does it: the live value changes, then an input event.
    private Task Type(string id, string text) => Do(
        $"$('#{id}').value = {System.Text.Json.JsonSerializer.Serialize(text)}; $('#{id}').dispatchEvent(new Event('input', {{bubbles: true}}))");

    private async Task Expect(string name, string expression, string expected)
    {
        // Retries for a few seconds: a slow machine (a CI runner) may not have applied the change yet.
        string? actual = null;
        for (var attempt = 0; attempt < 100; attempt++)
        {
            await Task.Delay(50);
            actual = await Eval(expression);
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
