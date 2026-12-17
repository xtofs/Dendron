namespace Dendron.WebView2;

/// <summary>A Windows window showing one HTML page in a WebView2, driven through <see cref="Ui"/>.</summary>
/// <remarks>
/// Create and run it on an [STAThread] Main. One window per process is supported.
/// Needs the WebView2 Runtime, which Windows 11 includes.
/// </remarks>
public sealed class DendronWindow : IDendronWindow
{
    private readonly WebView2Host _host;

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

    private DendronWindow(string title, int width, int height, bool developerTools, bool rememberBounds, Action<WebView2Host> load, PageContent? content)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Dendron.WebView2 runs on Windows only.");
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new InvalidOperationException("Create the window on an [STAThread] thread.");

        _host = new WebView2Host(title, width, height, developerTools, rememberBounds, content);
        Ui = new Dom(_host); // before loading, so the page's first message is not missed
        load(_host);
    }

    public Dom Ui { get; }

    public IWebViewHost Host => _host;

    /// <summary>Shows the window and returns once it has been closed.</summary>
    public void Run() => _host.Run();

    /// <summary>Closes the window, which ends <see cref="Run"/>. Callable from any thread.</summary>
    public void Close() => _host.RequestClose();
}
