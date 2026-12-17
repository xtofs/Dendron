namespace Dendron;

public static class DendronWindow
{
    /// <summary>The window for this operating system, showing a page served as dendron://app/.</summary>
    public static IDendronWindow Create(string title, int width, int height, PageContent page, bool developerTools = false, bool rememberBounds = true) =>
        new WkWebView.DendronWindow(title, width, height, page, developerTools, rememberBounds);
}
