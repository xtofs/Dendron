namespace Arbor.Samples;

internal static class SampleWindow
{
    /// <summary>The native host for this system. `--devtools` lets the page be inspected.</summary>
    public static IArborWindow Create(string[] args, string title, int width, int height, FileInfo page)
    {
        var devTools = args.Contains("--devtools");
        if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, page, devTools);
        if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, page, devTools);
        throw Unsupported();
    }

    public static IArborWindow Create(string[] args, string title, int width, int height, string html)
    {
        var devTools = args.Contains("--devtools");
        if (OperatingSystem.IsMacOS()) return new Arbor.WkWebView.ArborWindow(title, width, height, html, devTools);
        if (OperatingSystem.IsWindows()) return new Arbor.WebView2.ArborWindow(title, width, height, html, devTools);
        throw Unsupported();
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

    private static PlatformNotSupportedException Unsupported() =>
        new("Arbor has hosts for macOS and Windows only.");
}
