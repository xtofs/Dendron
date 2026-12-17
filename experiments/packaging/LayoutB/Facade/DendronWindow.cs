using System.Diagnostics.CodeAnalysis;

namespace Dendron;

public static class DendronWindow
{
    private const string Osx = "Dendron.WkWebView.DendronWindow, Dendron.WkWebView";
    private const string Win = "Dendron.WebView2.DendronWindow, Dendron.WebView2";

    /// <summary>The window for this operating system, showing a page served as dendron://app/.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2057", Justification = "Spike: trimming is not handled yet.")]
    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Spike: trimming is not handled yet.")]
    public static IDendronWindow Create(string title, int width, int height, PageContent page, bool developerTools = false, bool rememberBounds = true)
    {
        var name = OperatingSystem.IsMacOS() ? Osx : OperatingSystem.IsWindows() ? Win
            : throw new PlatformNotSupportedException("Dendron has hosts for macOS and Windows only.");
        var type = Type.GetType(name, throwOnError: true)!;
        return (IDendronWindow)Activator.CreateInstance(type, title, width, height, page, developerTools, rememberBounds)!;
    }
}
