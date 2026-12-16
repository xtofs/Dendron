using System.Runtime.InteropServices;
using System.Text.Json;
using static Arbor.WkWebView.ObjC;

namespace Arbor.WkWebView;

/// <summary>A macOS window showing one HTML page in a WKWebView, driven through <see cref="Ui"/>.</summary>
/// <remarks>Create and run it on the main thread. One window per process is supported.</remarks>
public sealed class ArborWindow : IArborWindow
{
    private readonly WkHost _host;
    private readonly nint _application;

    public ArborWindow(string title, int width, int height, string html)
    {
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException("Arbor.WkWebView runs on macOS only.");

        var pool = objc_autoreleasePoolPush();
        _application = Send(Class("NSApplication"), Sel("sharedApplication"));
        if (Send(Class("NSThread"), Sel("isMainThread")) == 0)
            throw new InvalidOperationException("Create the window on the main thread.");

        Send(_application, Sel("setActivationPolicy:"), 0); // a regular app, with a Dock icon
        Send(_application, Sel("setMainMenu:"), Menu.Create(title));

        _host = new WkHost(_application, title, width, height);
        Ui = new Dom(_host);
        _host.Load(html);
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
