using System.Diagnostics;
using System.Globalization;
using System.Net;
using Dendron;
using Dendron.DiagramDemo;
using Dendron.SvgChessDemo;

namespace Dendron.HtmlExperiment;

/// <summary>
/// Compares the demos' markup, written with Html, with what they built from plain strings before
/// (Baseline), and times both. `--browser` checks the escaping in a real WebView instead.
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--browser")) return BrowserCheck.Run(args);

        var game = new Game();
        game.Move(game.At(52)!, 36);
        game.Move(game.At(11)!, 27);
        game.Move(game.At(36)!, 27); // a capture

        // Values that are not whole numbers, under a culture that writes a decimal comma.
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        var diagram = Sample(12);
        var selected = diagram.Shapes[3];

        var failures = 0;
        failures += Same("chess board", PlainChess.Board(game), Dendron.SvgChessDemo.Render.Board(game));
        // The demo writes the space between plies as an entity; the handler version as the character.
        failures += Same("chess moves", PlainChess.Moves(game).Replace("&emsp;", " "), Dendron.SvgChessDemo.Render.Moves(game));
        failures += Same("diagram shapes", PlainDiagram.Shapes(diagram, selected), Dendron.DiagramDemo.Render.Shapes(diagram, selected));
        failures += Same("diagram links", PlainDiagram.Links(diagram), Dendron.DiagramDemo.Render.Links(diagram));

        // A Select without its (Html) cast yields strings. That must not pass quietly.
        try
        {
            Html wrong = $"<ul>{game.Moves.Select(m => $"<li>{m}</li>")}</ul>";
            Console.WriteLine($"FAIL strings in a collection gave: {wrong}");
            failures++;
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"ok   strings in a collection are refused: {ex.Message}");
        }

        foreach (var count in new[] { 50, 1000 })
        {
            var large = Sample(count);
            Time($"{count} shapes, plain strings", () => PlainDiagram.Shapes(large, null));
            Time($"{count} shapes, handler", () => Dendron.DiagramDemo.Render.Shapes(large, null).ToString());
        }

        Time("chess board, plain strings", () => PlainChess.Board(game));
        Time("chess board, handler", () => Dendron.SvgChessDemo.Render.Board(game).ToString());
        return failures;
    }

    private static Diagram Sample(int shapes)
    {
        var diagram = new Diagram();
        for (var i = 0; i < shapes; i++)
        {
            var shape = diagram.Add(i % 2 == 0 ? ShapeKind.Rectangle : ShapeKind.Ellipse, 10.5 + i % 25 * 28, 20.25 + i / 25 * 28);
            if (i % 5 == 0) shape.Label = $"<A> & \"B\" {i}";
        }
        for (var i = 1; i < shapes; i += 3) diagram.Connect(diagram.Shapes[i - 1], diagram.Shapes[i]);
        return diagram;
    }

    private static int Same(string name, string expected, Html actual)
    {
        var text = actual.ToString();
        var note = text == expected ? "identical"
            : WebUtility.HtmlDecode(text) == WebUtility.HtmlDecode(expected) ? "identical once entities are decoded"
            : null;
        Console.WriteLine($"{(note is null ? "FAIL" : "ok  ")} {name}: {note ?? "differs"}, {expected.Length} and {text.Length} characters");
        if (note is null) Console.WriteLine($"     demo:    {expected}\n     handler: {text}");
        return note is null ? 1 : 0;
    }

    private static void Time(string name, Func<string> render)
    {
        const int runs = 300;
        for (var i = 0; i < runs; i++) render(); // warm up

        var times = new double[runs];
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < runs; i++)
        {
            var start = Stopwatch.GetTimestamp();
            render();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / runs;
        Array.Sort(times);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{name,-32} median {times[runs / 2],7:F3} ms, {bytes / 1024.0,8:F1} KB allocated"));
    }
}
