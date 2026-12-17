using Dendron;
using Dendron.Samples;

namespace Dendron.HtmlExperiment;

/// <summary>Puts hostile values through the handler into a real page and reads them back.</summary>
internal static class BrowserCheck
{
    private const string Hostile = "\"'><img src=x onerror=\"window.broken=1\"> &amp; </title></textarea> é 😀";

    public static int Run(string[] args)
    {
        var app = SampleWindow.Create(args, "Dendron HTML handler check", 600, 300, """<body><div id="t"></div></body>""");
        _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ => Environment.Exit(2));
        app.Ui.Ready += () => _ = Task.Run(async () =>
        {
            Html markup = $"""
                <p id="text">{Hostile}</p>
                <p id="quoted" title="{Hostile}" data-v='{Hostile}'></p>
                <textarea id="area">{Hostile}</textarea>
                <svg><text id="svgtext">{Hostile}</text><g id="svgattr" data-v="{Hostile}"></g></svg>
                <p id="unquoted" title={"x onclick=window.broken=1"}></p>
                """;
            app.Ui["#t"].Html = markup;
            await Task.Delay(500);

            var failures = 0;
            async Task Check(string name, string expression, string expected)
            {
                var actual = await app.Host.EvaluateScriptAsync<string>($"String({expression})");
                var ok = actual == expected;
                if (!ok) failures++;
                Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(ok ? "" : $": got '{actual}'")}");
            }

            const string q = "document.querySelector";
            await Check("element text", $"{q}('#text').textContent", Hostile);
            await Check("double-quoted attribute", $"{q}('#quoted').getAttribute('title')", Hostile);
            await Check("single-quoted attribute", $"{q}('#quoted').dataset.v", Hostile);
            await Check("textarea", $"{q}('#area').value", Hostile);
            await Check("svg text", $"{q}('#svgtext').textContent", Hostile);
            await Check("svg attribute", $"{q}('#svgattr').getAttribute('data-v')", Hostile);
            await Check("no element or script got in", "document.querySelectorAll('img').length + ',' + window.broken", "0,undefined");
            // Outside the promise: an unquoted attribute lets a value add attributes of its own.
            await Check("unquoted attribute is NOT safe", $"{q}('#unquoted').hasAttribute('onclick')", "true");
            Environment.Exit(failures);
        });
        app.Run();
        return 2;
    }
}
