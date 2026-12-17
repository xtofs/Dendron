using System.Runtime.InteropServices;
using System.Text.Json;
using static Dendron.WkWebView.ObjC;

namespace Dendron.WkWebView;

/// <summary>A macOS window showing one HTML page in a WKWebView, driven through <see cref="Ui"/>.</summary>
/// <remarks>Create and run it on the main thread. One window per process is supported.</remarks>
public sealed class DendronWindow : IDendronWindow
{
    private readonly WkHost _host;
    private readonly nint _application;

    /// <summary>Shows a page given as a string.</summary>
    /// <param name="developerTools">Lets the page be inspected; leave off in shipped applications.</param>
    /// <param name="rememberBounds">Restores the size and position of the last run, and saves them on close.</param>
    public DendronWindow(string title, int width, int height, string html, bool developerTools = false, bool rememberBounds = true)
        : this(title, width, height, developerTools, rememberBounds, host => host.Load(html), null)
    {
    }

    /// <summary>Shows a page from a file, which may link to files in its folder.</summary>
    /// <param name="developerTools">Lets the page be inspected; leave off in shipped applications.</param>
    /// <param name="rememberBounds">Restores the size and position of the last run, and saves them on close.</param>
    public DendronWindow(string title, int width, int height, FileInfo page, bool developerTools = false, bool rememberBounds = true)
        : this(title, width, height, developerTools, rememberBounds, host => host.Load(page), null)
    {
    }

    /// <summary>Shows a page served from memory as <c>dendron://app/</c>, with relative links to its other files.</summary>
    public DendronWindow(string title, int width, int height, PageContent page, bool developerTools = false, bool rememberBounds = true)
        : this(title, width, height, developerTools, rememberBounds, host => host.Load(page), page)
    {
    }

    private DendronWindow(string title, int width, int height, bool developerTools, bool rememberBounds, Action<WkHost> load, PageContent? content)
    {
        if (!OperatingSystem.IsMacOS()) { throw new PlatformNotSupportedException("Dendron.WkWebView runs on macOS only."); }

        var pool = objc_autoreleasePoolPush();
        _application = Send(Class("NSApplication"), Sel("sharedApplication"));
        if (Send(Class("NSThread"), Sel("isMainThread")) == 0)
            throw new InvalidOperationException("Create the window on the main thread.");

        Send(_application, Sel("setActivationPolicy:"), 0); // a regular app, with a Dock icon
        Send(_application, Sel("setMainMenu:"), Menu.Create(title));

        _host = new WkHost(_application, title, width, height, developerTools, rememberBounds, content);
        Ui = new Dom(_host);
        load(_host);
        objc_autoreleasePoolPop(pool);
    }

    public Dom Ui { get; }

    public IWebViewHost Host => _host;

    /// <summary>Shows the window and returns once it has been closed.</summary>
    public void Run()
    {
        _host.Show();
        Send(_application, Sel("activateIgnoringOtherApps:"), 1);
        Send(_application, Sel("run"));
    }

    /// <summary>Closes the window, which ends <see cref="Run"/>. Callable from any thread.</summary>
    public void Close() => _host.RequestClose();
}
