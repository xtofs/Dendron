namespace Dendron;

/// <summary>
/// The window for the operating system the application runs on. The host classes behind it are
/// internal: an application writes this and nothing else, whatever the system.
/// </summary>
public static class DendronWindow
{
    /// <summary>A window showing a page served as dendron://app/ (see <see cref="PageContent"/>).</summary>
    /// <param name="developerTools">Whether the page can be inspected; by default when DENDRON_DEVTOOLS=1 is set.</param>
    public static IDendronWindow Create(string title, int width, int height, PageContent page, DeveloperTools developerTools = DeveloperTools.WhenRequested, bool rememberBounds = true) =>
#if DENDRON_MACOS
        new WkWebView.DendronWindow(title, width, height, page, developerTools.IsOn(), rememberBounds);
#elif DENDRON_WINDOWS
        new WebView2.DendronWindow(title, width, height, page, developerTools.IsOn(), rememberBounds);
#else
        throw Unsupported();
#endif

    /// <summary>A window showing a page given as a string; it has no dendron://app/ origin.</summary>
    public static IDendronWindow Create(string title, int width, int height, string html, DeveloperTools developerTools = DeveloperTools.WhenRequested, bool rememberBounds = true) =>
#if DENDRON_MACOS
        new WkWebView.DendronWindow(title, width, height, html, developerTools.IsOn(), rememberBounds);
#elif DENDRON_WINDOWS
        new WebView2.DendronWindow(title, width, height, html, developerTools.IsOn(), rememberBounds);
#else
        throw Unsupported();
#endif

#if !DENDRON_MACOS && !DENDRON_WINDOWS
    private static PlatformNotSupportedException Unsupported() => new("This build of Dendron has no host for this system.");
#endif
}
