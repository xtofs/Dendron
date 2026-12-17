using Dendron;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = DendronWindow.Create("Dendron package check", 400, 300, PageContent.FromEmbedded(typeof(Program).Assembly));
        app.Ui.Ready += () =>
        {
            app.Ui["#h"].Text = "hello";
            if (!args.Contains("--selftest")) return;
            _ = Task.Run(async () =>
            {
                await Task.Delay(500);
                var text = await app.Host.EvaluateScriptAsync<string>("{ String(document.querySelector('#h').textContent) }");
                Console.WriteLine($"host {app.GetType().FullName}; text={text}");
                Console.WriteLine(text == "hello" ? "PASS" : "FAIL");
                Environment.Exit(text == "hello" ? 0 : 1);
            });
        };
        app.Run();
    }
}
