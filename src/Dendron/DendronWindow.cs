namespace Dendron;

/// <summary>
/// The window for the operating system the application runs on. The host classes behind it are
/// internal: an application writes this and nothing else, whatever the system.
/// </summary>
public static class DendronWindow
{
    /// <summary>A window showing a page served as dendron://app/ (see <see cref="PageContent"/>).</summary>
    public static IDendronWindow Create(string title, int width, int height, PageContent page, bool developerTools = false, bool rememberBounds = true) =>
#if DENDRON_MACOS
        new WkWebView.DendronWindow(title, width, height, page, developerTools, rememberBounds);
#elif DENDRON_WINDOWS
        new WebView2.DendronWindow(title, width, height, page, developerTools, rememberBounds);
#else
        throw Unsupported();
#endif

    /// <summary>A window showing a page given as a string; it has no dendron://app/ origin.</summary>
    public static IDendronWindow Create(string title, int width, int height, string html, bool developerTools = false, bool rememberBounds = true) =>
#if DENDRON_MACOS
        new WkWebView.DendronWindow(title, width, height, html, developerTools, rememberBounds);
#elif DENDRON_WINDOWS
        new WebView2.DendronWindow(title, width, height, html, developerTools, rememberBounds);
#else
        throw Unsupported();
#endif

#if !DENDRON_MACOS && !DENDRON_WINDOWS
    private static PlatformNotSupportedException Unsupported() => new("This build of Dendron has no host for this system.");
#endif
}
