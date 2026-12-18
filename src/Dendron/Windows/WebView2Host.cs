using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dendron.Hosting;
using Microsoft.Web.WebView2.Core;
using static Dendron.WebView2.Win32;

namespace Dendron.WebView2;

/// <summary>IWebViewHost over WebView2 in a plain Win32 window, without WinForms or WPF.</summary>
internal sealed class WebView2Host : IWebViewHost
{
    private const string ClassName = "DendronWindow";

    // The injected script runs in iframes too; only the top page talks to C#.
    private static readonly string Script = $$"""
        if (window === window.top) {
        {{ScriptChannel.Shim(
            send: "text => window.chrome.webview.postMessage(text)",
            receive: "run => window.chrome.webview.addEventListener('message', e => run(e.data))")}}
        {{DendronRuntime.Script}}
        }
        """;

    // One window per process, so the window procedure can find it here.
    private static WebView2Host? _current;

    private readonly ScriptChannel _channel;
    private readonly UiThread _ui;
    private readonly nint _window;
    private readonly bool _developerTools;
    private readonly bool _rememberBounds;
    private readonly PageContent? _content;
    private CoreWebView2Environment? _environment;
    private bool _maximize;
    private CoreWebView2Controller? _controller;
    private CoreWebView2? _webView;
    private bool _closed; // window thread only

    public unsafe WebView2Host(string title, int width, int height, bool developerTools, bool rememberBounds, PageContent? content = null)
    {
        if (_current is not null) throw new InvalidOperationException("Only one window per process is supported.");

        // Before any window exists. Fails harmlessly if the process has already chosen.
        SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        var instance = GetModuleHandleW(null);
        var windowClass = new WNDCLASSEXW
        {
            cbSize = (uint)sizeof(WNDCLASSEXW),
            lpfnWndProc = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&WindowProc,
            hInstance = instance,
            hCursor = LoadCursorW(0, IDC_ARROW),
            hbrBackground = COLOR_WINDOW + 1,
            lpszClassName = Marshal.StringToHGlobalUni(ClassName), // lives as long as the class
        };
        if (RegisterClassExW(in windowClass) == 0) throw LastError("RegisterClassExW");

        _developerTools = developerTools;
        _content = content;
        _current = this;
        _window = CreateWindowExW(0, ClassName, title, WS_OVERLAPPEDWINDOW, 0, 0, 0, 0, 0, 0, instance, 0);
        if (_window == 0) throw LastError("CreateWindowExW");
        SizeAndCenter(width, height);
        _rememberBounds = rememberBounds;
        if (rememberBounds) RestoreBounds();

        _ui = new UiThread(_window);
        _channel = new ScriptChannel(envelope => _ui.Post(() =>
        {
            if (!_closed) _webView!.PostWebMessageAsJson(envelope);
        }));

        PumpUntilDone(InitializeAsync);
    }

    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

    public Task ExecuteScriptAsync(string script) => _channel.ExecuteAsync(script);

    public Task<T?> EvaluateScriptAsync<T>(string script) => _channel.EvaluateAsync<T>(script);

    public void Load(string html) => _webView!.NavigateToString(html); // limited to 2 MB

    public void Load(PageContent page) => _webView!.Navigate(page.Url());

    public void Run()
    {
        if (_closed) return;

        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(_ui);
        try
        {
            ShowWindow(_window, _maximize ? SW_SHOWMAXIMIZED : SW_SHOW);
            SetForegroundWindow(_window);
            _controller!.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);

            while (GetMessageW(out var message, 0, 0, 0) > 0) Dispatch(in message);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    public void RequestClose() => PostMessageW(_window, WM_CLOSE, 0, 0);

    // WebView2 is created asynchronously and reports back through the message loop,
    // so the constructor has to run one until that has happened.
    private void PumpUntilDone(Func<Task> start)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(_ui);
        try
        {
            var task = start();

            // Wakes GetMessage even if the task finished without a message of its own.
            task.ContinueWith(_ => PostMessageW(_window, WM_NULL, 0, 0), TaskScheduler.Default);

            while (!task.IsCompleted && GetMessageW(out var message, 0, 0, 0) > 0) Dispatch(in message);
            if (!task.IsCompleted) throw new InvalidOperationException("The window closed before WebView2 was ready.");
            task.GetAwaiter().GetResult();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    private async Task InitializeAsync()
    {
        // The default is next to the executable, which may not be writable.
        var data = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Assembly.GetEntryAssembly()?.GetName().Name ?? "Dendron",
            "WebView2");

        // The page's files are answered from memory as dendron://app/..., as on macOS.
        // A secure context, so features that need one behave as they do for https pages.
        // The registrations can only be given to the constructor; the property is null otherwise.
        var options = _content is null ? null : new CoreWebView2EnvironmentOptions(customSchemeRegistrations:
        [
            new CoreWebView2CustomSchemeRegistration(PageContent.Scheme)
            {
                HasAuthorityComponent = true,
                TreatAsSecure = true,
            },
        ]);

        var environment = _environment = await CoreWebView2Environment.CreateAsync(userDataFolder: data, options: options);
        _controller = await environment.CreateCoreWebView2ControllerAsync(_window);
        _webView = _controller.CoreWebView2;

        // A page that sets no background would otherwise show the system theme's colour (black in dark
        // mode) behind the browser's default black text. White matches WKWebView on macOS.
        _controller.DefaultBackgroundColor = System.Drawing.Color.White;

        // F5 and Ctrl+R would reload the page and lose what C# rendered into it.
        _webView.Settings.AreBrowserAcceleratorKeysEnabled = false;

        _webView.Settings.AreDevToolsEnabled = _developerTools; // WebView2's default is on
        if (_developerTools)
            _controller.AcceleratorKeyPressed += (_, e) => Guard(() => OpenDevToolsOnF12(e));
        _webView.ContextMenuRequested += (_, e) => Guard(() => RemoveReload(e.MenuItems));
        _webView.WebMessageReceived += (_, e) => Guard(() => Received(e.TryGetWebMessageAsString()));
        _webView.ProcessFailed += (_, e) =>
            Console.Error.WriteLine($"Dendron.WebView2: WebView2 process failed: {e.ProcessFailedKind}");
        await _webView.AddScriptToExecuteOnDocumentCreatedAsync(Script);

        if (_content is not null)
        {
            _webView.AddWebResourceRequestedFilter($"{PageContent.Scheme}://{PageContent.Authority}/*", CoreWebView2WebResourceContext.All);
            _webView.WebResourceRequested += (_, e) => Guard(() => Serve(e));
        }

        FitWebView();
    }

    private void Serve(CoreWebView2WebResourceRequestedEventArgs e)
    {
        var found = _content!.TryGet(new Uri(e.Request.Uri).AbsolutePath, out var bytes, out var type);
        if (!found) (bytes, type) = ([], "text/plain");

        var charset = PageContent.IsText(type) ? "; charset=utf-8" : "";
        e.Response = _environment!.CreateWebResourceResponse(
            new MemoryStream(bytes), found ? 200 : 404, found ? "OK" : "Not Found",
            $"Content-Type: {type}{charset}\r\nContent-Length: {bytes.Length}");
    }

    // F12 went with the other accelerator keys, so it is handled here.
    private void OpenDevToolsOnF12(CoreWebView2AcceleratorKeyPressedEventArgs e)
    {
        const uint f12 = 0x7B;
        if (e.VirtualKey != f12 || e.KeyEventKind != CoreWebView2KeyEventKind.KeyDown) return;

        e.Handled = true;
        _ui.Post(() => _webView!.OpenDevToolsWindow());
    }

    // As on macOS: a reload would lose everything C# rendered into the page.
    private static void RemoveReload(IList<CoreWebView2ContextMenuItem> items)
    {
        for (var i = items.Count - 1; i >= 0; i--)
            if (items[i].Name == "reload") items.RemoveAt(i);

        // Do not leave a separator at either end.
        while (items.Count > 0 && items[0].Kind == CoreWebView2ContextMenuItemKind.Separator)
            items.RemoveAt(0);
        while (items.Count > 0 && items[^1].Kind == CoreWebView2ContextMenuItemKind.Separator)
            items.RemoveAt(items.Count - 1);
    }

    private void Received(string message)
    {
        if (_channel.Receive(message) is { } received)
            MessageReceived?.Invoke(this, new MessageReceivedEventArgs(received));
    }

    // width and height are the page's size at 100% scaling, not including the frame.
    private void SizeAndCenter(int width, int height)
    {
        var dpi = GetDpiForWindow(_window);
        var rect = new RECT { right = (int)(width * dpi / 96), bottom = (int)(height * dpi / 96) };
        AdjustWindowRectExForDpi(ref rect, WS_OVERLAPPEDWINDOW, 0, 0, dpi);
        var (w, h) = (rect.right - rect.left, rect.bottom - rect.top);

        SystemParametersInfoW(SPI_GETWORKAREA, 0, out var area, 0);
        var x = area.left + Math.Max(0, (area.right - area.left - w) / 2);
        var y = area.top + Math.Max(0, (area.bottom - area.top - h) / 2);
        SetWindowPos(_window, 0, x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE);
    }

    // "left top right bottom maximized": the restored bounds, so a maximized or minimized
    // window is remembered by the size it goes back to. Windows measures them from the work
    // area, which is what Get- and SetWindowPlacement both use.
    private void RestoreBounds()
    {
        var parts = WindowState.Load()?.Split(' ');
        if (parts is not { Length: 5 } || !parts.All(p => int.TryParse(p, out _))) return;

        var n = parts.Select(int.Parse).ToArray();
        var placement = new WINDOWPLACEMENT
        {
            length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>(),
            showCmd = SW_HIDE, // Run shows it
            normal = new RECT { left = n[0], top = n[1], right = n[2], bottom = n[3] },
        };

        // Ignore a window that is tiny or on no monitor (one was unplugged).
        if (n[2] - n[0] < 200 || n[3] - n[1] < 150 || MonitorFromRect(in placement.normal, MONITOR_DEFAULTTONULL) == 0) return;

        SetWindowPlacement(_window, in placement);
        _maximize = n[4] == 1;
    }

    private void SaveBounds()
    {
        var placement = new WINDOWPLACEMENT { length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (GetWindowPlacement(_window, ref placement) == 0) return;

        var maximized = placement.showCmd == SW_SHOWMAXIMIZED || (placement.flags & WPF_RESTORETOMAXIMIZED) != 0;
        var r = placement.normal;
        WindowState.Save($"{r.left} {r.top} {r.right} {r.bottom} {(maximized ? 1 : 0)}");
    }

    private void FitWebView()
    {
        if (_controller is null) return;
        GetClientRect(_window, out var rect);
        _controller.Bounds = new Rectangle(0, 0, rect.right, rect.bottom);
    }

    private nint? Handle(uint message, nint wParam, nint lParam)
    {
        switch (message)
        {
            case WM_APP:
                _ui.RunNext();
                return 0;

            case WM_SIZE:
                if (_controller is not null)
                {
                    _controller.IsVisible = wParam != SIZE_MINIMIZED;
                    if (wParam != SIZE_MINIMIZED) FitWebView();
                }
                return 0;

            case WM_MOVE:
                _controller?.NotifyParentWindowPositionChanged(); // keeps popups in place
                return 0;

            case WM_SETFOCUS:
                _controller?.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
                return 0;

            case WM_DPICHANGED:
                var suggested = Marshal.PtrToStructure<RECT>(lParam);
                SetWindowPos(_window, 0, suggested.left, suggested.top,
                    suggested.right - suggested.left, suggested.bottom - suggested.top,
                    SWP_NOZORDER | SWP_NOACTIVATE);
                return 0;

            case WM_DESTROY:
                if (_rememberBounds) SaveBounds();
                _closed = true;
                _channel.Close();
                _controller?.Close();
                PostQuitMessage(0);
                return 0;

            default:
                return null; // includes WM_CLOSE, which destroys the window
        }
    }

    private static void Dispatch(in MSG message)
    {
        TranslateMessage(in message);
        DispatchMessageW(in message);
    }

    [UnmanagedCallersOnly]
    private static nint WindowProc(nint window, uint message, nint wParam, nint lParam)
    {
        nint? result = null;

        // Messages sent while CreateWindowExW is still running have no window to act on yet.
        if (_current is { } host && host._window == window)
            Guard(() => result = host.Handle(message, wParam, lParam));

        return result ?? DefWindowProcW(window, message, wParam, lParam);
    }

    private static InvalidOperationException LastError(string function) =>
        new($"{function} failed with error {Marshal.GetLastPInvokeError()}.");

    // An exception that reaches native code would kill the process.
    private static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Dendron.WebView2: {ex}");
        }
    }
}
