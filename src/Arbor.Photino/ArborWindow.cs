using System.Text.RegularExpressions;
using Photino.NET;

namespace Arbor.Photino;

/// <summary>A desktop window showing one HTML page, driven through <see cref="Ui"/>.</summary>
/// <remarks>Create and run it on an [STAThread] Main; Windows requires that.</remarks>
public sealed partial class ArborWindow : IArborWindow
{
    private readonly PhotinoWindow _window;

    /// <summary>Shows a page given as a string.</summary>
    /// <param name="developerTools">Lets the page be inspected; leave off in shipped applications.</param>
    public ArborWindow(string title, int width, int height, string html, bool developerTools = false)
        : this(title, width, height, developerTools, window => window.LoadRawString(Inject(html)))
    {
    }

    /// <summary>Shows a page from a file, which may link to files in its folder.</summary>
    /// <remarks>
    /// The folder is copied, and the runtime is added to the page in the copy.
    /// </remarks>
    /// <param name="developerTools">Lets the page be inspected; leave off in shipped applications.</param>
    public ArborWindow(string title, int width, int height, FileInfo page, bool developerTools = false)
        : this(title, width, height, developerTools, window => Load(window, page))
    {
    }

    private ArborWindow(string title, int width, int height, bool developerTools, Action<PhotinoWindow> load)
    {
        _window = new PhotinoWindow()
            .SetLogVerbosity(0)
            .SetDevToolsEnabled(developerTools) // Photino's default is on
            .SetTitle(title)
            .SetUseOsDefaultSize(false)
            .SetSize(width, height)
            .Center();

        var host = new PhotinoHost(_window);
        _window.RegisterWindowClosingHandler((_, _) =>
        {
            host.Close();
            return false; // false lets the window close
        });
        Host = host;
        Ui = new Dom(host);
        load(_window);
    }

    public Dom Ui { get; }

    /// <summary>For the rare case that needs raw script access.</summary>
    public IWebViewHost Host { get; }

    /// <summary>Shows the window and blocks until it is closed.</summary>
    /// <remarks>
    /// On macOS closing the window ends the process with exit code 0 and this never
    /// returns, so do not rely on code placed after it.
    /// </remarks>
    public void Run() => _window.WaitForClose();

    private static void Load(PhotinoWindow window, FileInfo page)
    {
        if (!page.Exists) throw new FileNotFoundException("The page was not found.", page.FullName);

        window.Load(new Uri(PageFiles.Copy(page, Inject).FullName));
    }

    private static string Inject(string html)
    {
        var scripts = $"<script>{PhotinoHost.Shim}\n{ArborRuntime.Script}</script>";
        var head = HeadTag().Match(html);

        // Without a <head>, prepend, keeping a doctype first to avoid quirks mode.
        return head.Success
            ? html.Insert(head.Index + head.Length, scripts)
            : $"<!DOCTYPE html><head><meta charset=\"utf-8\">{scripts}</head>"
              + Doctype().Replace(html, "");
    }

    [GeneratedRegex(@"<head(\s[^>]*)?>", RegexOptions.IgnoreCase)]
    private static partial Regex HeadTag();

    [GeneratedRegex(@"^\s*<!DOCTYPE[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Doctype();
}
