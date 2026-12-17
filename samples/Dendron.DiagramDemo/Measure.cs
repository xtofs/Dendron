namespace Dendron.DiagramDemo;

/// <summary>
/// `--measure`: times drags and re-renders for docs/phase-7.md. Events are synthetic, so the
/// times cover page -> C# -> page, not input hardware or painting.
/// </summary>
internal sealed class Measure
{
    private readonly IDendronWindow _app;
    private readonly Editor _editor;

    public Measure(IDendronWindow app, Editor editor)
    {
        (_app, _editor) = (app, editor);
        Console.WriteLine($"host {app.GetType().FullName}");
        app.Ui.Error += message => Console.WriteLine($"error {message}");
        app.Ui.Ready += () => _ = Task.Run(RunAsync);
        _ = Task.Delay(TimeSpan.FromSeconds(180)).ContinueWith(_ => { Console.WriteLine("timeout"); Environment.Exit(1); });
    }

    private async Task RunAsync()
    {
        try
        {
            await Task.Delay(1000); // let the window appear
            await _app.Host.ExecuteScriptAsync(SelfTest.IgnoreRealInput);
            foreach (var links in new[] { 1, 20 })
            {
                await Reset(links + 1, links);
                Console.WriteLine($"drag, {links} link(s): {await Eval(OneAtATime)}");
                Console.WriteLine($"drag, {links} link(s), a move every 8 ms: {await Eval(Stream)}");
            }

            foreach (var count in new[] { 50, 200, 1000 })
            {
                await Reset(count, 0);
                Console.WriteLine($"add a shape to {count}: {await Eval(AddShape)}");
                await Reset(count, 1);
                Console.WriteLine($"drag among {count}: {await Eval(OneAtATime)}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            Environment.Exit(1);
        }
        Environment.Exit(0);
    }

    // Shape 1 is the hub of the links. No handlers are running meanwhile.
    private async Task Reset(int shapes, int links)
    {
        _editor.Replace(diagram =>
        {
            diagram.Shapes.Clear();
            diagram.Links.Clear();
            for (var i = 0; i < shapes; i++)
                diagram.Add(i % 2 == 0 ? ShapeKind.Rectangle : ShapeKind.Ellipse, 20 + i % 25 * 28, 20 + i / 25 % 20 * 28);
            for (var i = 1; i <= links; i++)
                diagram.Connect(diagram.Shapes[0], diagram.Shapes[i]);
        });
        await Task.Delay(500);
    }

    private async Task<string?> Eval(string script) => await _app.Host.EvaluateScriptAsync<string>(script);

    private const string Common = """
        const $ = s => document.querySelector(s);
        const sleep = ms => new Promise(r => setTimeout(r, ms));
        const pointer = (target, type, x) => target.dispatchEvent(new PointerEvent(type, { bubbles: true, clientX: x, clientY: 0 }));
        const summary = times => {
          times.sort((a, b) => a - b);
          const at = q => times[Math.min(times.length - 1, Math.floor(q * times.length))].toFixed(0);
          return `median ${at(0.5)} ms, p95 ${at(0.95)} ms, max ${at(1)} ms (n=${times.length})`;
        };
        const shape = $('[data-shape]');
        const left = () => Number(shape.getAttribute('transform').match(/translate\((\S+)/)[1]);
        const changed = (node, options) => new Promise(r => {
          const observer = new MutationObserver(() => { observer.disconnect(); r(); });
          observer.observe(node, options);
        });
        """;

    private const string OneAtATime = "(async () => {" + Common + """
          pointer(shape.firstElementChild, 'pointerdown', 0);
          await sleep(200); // until C# listens for moves
          const times = [];
          for (let i = 1; i <= 100; i++) {
            const moved = changed(shape, { attributeFilter: ['transform'] });
            const start = performance.now();
            pointer(document.body, 'pointermove', i);
            await moved;
            times.push(performance.now() - start);
          }
          pointer(document.body, 'pointerup', 100);
          await sleep(200);
          return summary(times);
        })()
        """;

    // As a mouse would: moves arrive whether or not the last one has been handled.
    private const string Stream = "(async () => {" + Common + """
          const start = left(), sent = [], times = [];
          pointer(shape.firstElementChild, 'pointerdown', 0);
          await sleep(200);

          const observer = new MutationObserver(() => {
            const i = Math.round(left() - start);
            if (sent[i]) times.push(performance.now() - sent[i]);
          });
          observer.observe(shape, { attributeFilter: ['transform'] });

          // Each frame: do the canvas, the links and the panel agree?
          let frames = 0, torn = 0, running = true;
          const links = [...document.querySelectorAll('.link')];
          const width = Number(shape.firstElementChild.getAttribute('width'));
          const frame = () => {
            const x = left();
            frames++;
            if (Number($('#x').value) !== x || links.some(l => Number(l.getAttribute('d').split(' ')[1]) !== x + width / 2)) torn++;
            if (running) requestAnimationFrame(frame);
          };
          requestAnimationFrame(frame);

          for (let i = 1; i <= 200; i++) {
            sent[i] = performance.now();
            pointer(document.body, 'pointermove', i);
            await sleep(8);
          }
          await sleep(500);
          running = false;
          observer.disconnect();
          pointer(document.body, 'pointerup', 200);
          await sleep(200);
          return `${summary(times)}; ${torn} of ${frames} frames with canvas, links and panel out of step`;
        })()
        """;

    private const string AddShape = "(async () => {" + Common + """
          const times = [];
          for (let i = 0; i < 20; i++) {
            const rendered = changed($('#shapes'), { childList: true });
            const start = performance.now();
            $('#add-rectangle').click();
            await rendered;
            $('#shapes').getBoundingClientRect(); // includes layout
            times.push(performance.now() - start);
            await sleep(50);
          }
          return summary(times);
        })()
        """;
}
