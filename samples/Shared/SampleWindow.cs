using System.Reflection;

namespace Dendron.Samples;

internal static class SampleWindow
{
    /// <summary>
    /// The native host for this system, showing the page embedded in <paramref name="assembly"/>.
    /// `--devtools` lets the page be inspected. DENDRON_UI=folder serves the page from that folder
    /// instead, so edits show after a restart without a rebuild.
    /// </summary>
    public static IDendronWindow Create(string[] args, string title, int width, int height, Assembly assembly)
    {
        var (devTools, remember) = Options(args);
        var folder = Environment.GetEnvironmentVariable("DENDRON_UI");
        var page = string.IsNullOrEmpty(folder) ? PageContent.FromEmbedded(assembly) : PageContent.FromFolder(folder);
        return DendronWindow.Create(title, width, height, page, devTools, remember);
    }

    public static IDendronWindow Create(string[] args, string title, int width, int height, string html)
    {
        var (devTools, remember) = Options(args);
        return DendronWindow.Create(title, width, height, html, devTools, remember);
    }

    /// <summary>
    /// Call first in Main. Prints the options and exits with 2 if args holds one that is not
    /// listed, so a mistyped switch is not ignored. `--devtools` is always known.
    /// </summary>
    public static void CheckOptions(string[] args, params string[] options)
    {
        string[] known = [.. options, "--devtools"];
        var unknown = args.Where(a => !known.Contains(a)).ToList();
        if (unknown.Count == 0) return;

        foreach (var option in unknown)
        {
            var near = known.FirstOrDefault(k => Distance(k, option) <= 2);
            Console.Error.WriteLine($"Unknown option '{option}'." + (near is null ? "" : $" Did you mean '{near}'?"));
        }
        Console.Error.WriteLine($"Options: {string.Join(" ", known)}");
        Environment.Exit(2);
    }

    // Edit distance, enough to catch a dropped, added or swapped letter.
    private static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = above;
            }
        }
        return row[b.Length];
    }

    // Self-tests and measurements neither read nor write where the window was.
    private static (bool DevTools, bool Remember) Options(string[] args) =>
        (args.Contains("--devtools"), args.All(a => a == "--devtools"));
}
