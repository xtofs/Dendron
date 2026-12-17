using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dendron.Hosting;
using static Dendron.WkWebView.ObjC;

namespace Dendron.WkWebView;

/// <summary>
/// IWebViewHost over WKWebView. Results come back as messages rather than through
/// evaluateJavaScript's completion handler, which would need an Objective-C block.
/// </summary>
internal sealed class WkHost : IWebViewHost
{
    private static readonly string Shim = ScriptChannel.Shim(
        send: "text => window.webkit.messageHandlers.dendron.postMessage(text)",
        receive: "run => window.dendronHostRun = run");

    // One window per process, so the Objective-C callbacks can find it here.
    private static WkHost? _current;

    private readonly ScriptChannel _channel;
    private readonly nint _application;
    private readonly nint _window;
    private readonly nint _webView;
    private readonly bool _rememberBounds;
    private readonly PageContent? _content;
    private bool _closed; // main thread only

    public WkHost(nint application, string title, int width, int height, bool developerTools, bool rememberBounds, PageContent? content = null)
    {
        if (_current is not null) throw new InvalidOperationException("Only one window per process is supported.");

        _application = application;
        _content = content;
        _channel = new ScriptChannel(envelope => OnMainThread(() =>
            Send(_webView!, Sel("evaluateJavaScript:completionHandler:"), ObjC.String($"dendronHostRun({envelope})"), 0)));

        var target = Send(Send(CreateDelegateClass(), Sel("alloc")), Sel("init"));

        var configuration = New("WKWebViewConfiguration");
        if (developerTools) // adds Inspect Element to the context menu
            Send(Send(configuration, Sel("preferences")), Sel("setValue:forKey:"),
                Send(Class("NSNumber"), Sel("numberWithBool:"), 1), ObjC.String("developerExtrasEnabled"));
        if (_content is not null) // the page's files are answered from memory, as dendron://app/...
            Send(configuration, Sel("setURLSchemeHandler:forURLScheme:"), Send(Send(CreateSchemeHandlerClass(), Sel("alloc")), Sel("init")), ObjC.String(PageContent.Scheme));
        var contentController = Send(configuration, Sel("userContentController"));
        Send(contentController, Sel("addScriptMessageHandler:name:"), target, ObjC.String("dendron"));

        // Injected at document start into every page this view loads.
        var script = Send(Send(Class("WKUserScript"), Sel("alloc")),
            Sel("initWithSource:injectionTime:forMainFrameOnly:"),
            ObjC.String($"{Shim}\n{DendronRuntime.Script}"), 0, (byte)1);
        Send(contentController, Sel("addUserScript:"), script);

        var frame = new Rect(0, 0, width, height);
        _webView = Send(Send(CreateWebViewClass(), Sel("alloc")), Sel("initWithFrame:configuration:"), frame, configuration);

        // From macOS 13.3, Safari's Web Inspector may only attach to views that allow it.
        if (developerTools && OperatingSystem.IsMacOSVersionAtLeast(13, 3))
            Send(_webView, Sel("setInspectable:"), 1);

        const nint titled = 1, closable = 2, miniaturizable = 4, resizable = 8, buffered = 2;
        _window = Send(Send(Class("NSWindow"), Sel("alloc")), Sel("initWithContentRect:styleMask:backing:defer:"),
            frame, titled | closable | miniaturizable | resizable, buffered, (byte)0);
        Send(_window, Sel("setReleasedWhenClosed:"), 0);
        Send(_window, Sel("setTitle:"), ObjC.String(title));
        Send(_window, Sel("setContentView:"), _webView);
        Send(_window, Sel("setDelegate:"), target);
        Send(_window, Sel("center"));
        _rememberBounds = rememberBounds;
        if (rememberBounds) RestoreBounds();

        _current = this;
    }

    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

    public Task ExecuteScriptAsync(string script) => _channel.ExecuteAsync(script);

    public Task<T?> EvaluateScriptAsync<T>(string script) => _channel.EvaluateAsync<T>(script);

    public void Load(string html) =>
        Send(_webView, Sel("loadHTMLString:baseURL:"), ObjC.String(html), 0);

    public void Load(PageContent page) =>
        Send(_webView, Sel("loadRequest:"), Send(Class("NSURLRequest"), Sel("requestWithURL:"),
            Send(Class("NSURL"), Sel("URLWithString:"), ObjC.String(page.Url()))));

    public void Show()
    {
        Send(_window, Sel("makeKeyAndOrderFront:"), 0);
        Send(_window, Sel("makeFirstResponder:"), _webView);
    }

    public void RequestClose() => OnMainThread(() => Send(_window, Sel("performClose:"), 0));

    private void Received(string message)
    {
        if (_channel.Receive(message) is { } received)
            MessageReceived?.Invoke(this, new MessageReceivedEventArgs(received));
    }

    // AppKit writes the frame as text: "x y width height" in screen coordinates, then the screen
    // it was on. Only the frame is used. setFrameFromString: puts a window that is not shown yet
    // on the main screen, whichever screen was saved.
    private void RestoreBounds()
    {
        if (WindowState.Load() is not { Length: > 0 } saved) return;

        var parts = saved.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var n = new double[4];
        if (parts.Length < 4 || !n.Select((_, i) => double.TryParse(parts[i], System.Globalization.CultureInfo.InvariantCulture, out n[i])).All(ok => ok)) return;
        if (n[2] < 100 || n[3] < 100) return;

        var centered = Text(Send(_window, Sel("stringWithSavedFrame")));
        Send(_window, Sel("setFrame:display:"), new Rect(n[0], n[1], n[2], n[3]), 0);

        // A window that is on no screen (a monitor was unplugged) goes back to the default.
        if (Send(_window, Sel("screen")) == 0 && centered is not null)
            Send(_window, Sel("setFrameFromString:"), ObjC.String(centered));
    }

    // Not while zoomed, minimized or full screen: the file keeps the last normal bounds.
    private void SaveBounds()
    {
        const nint fullScreen = 1 << 14;
        bool Is(string question) => (Send(_window, Sel(question)) & 0xFF) != 0;
        if (Is("isZoomed") || Is("isMiniaturized") || (Send(_window, Sel("styleMask")) & fullScreen) != 0) return;

        if (Text(Send(_window, Sel("stringWithSavedFrame"))) is { } frame) WindowState.Save(frame);
    }

    private void Closed()
    {
        if (_rememberBounds) SaveBounds();
        _closed = true;
        _channel.Close();

        // stop: takes effect after the next event, so post an empty one.
        Send(_application, Sel("stop:"), 0);
        const nint applicationDefined = 15;
        var wake = SendEvent(Class("NSEvent"),
            Sel("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"),
            applicationDefined, default, 0, 0, 0, 0, 0, 0, 0);
        Send(_application, Sel("postEvent:atStart:"), wake, 1);
    }

    // Queued even when already on the main thread, so that call order is kept.
    private unsafe void OnMainThread(Action action)
    {
        Action guarded = () => { if (!_closed) action(); };
        dispatch_async_f(MainQueue, GCHandle.ToIntPtr(GCHandle.Alloc(guarded)), &Invoke);
    }

    [UnmanagedCallersOnly]
    private static void Invoke(nint context)
    {
        var handle = GCHandle.FromIntPtr(context);
        var action = (Action)handle.Target!;
        handle.Free();
        Guard(action);
    }

    // The window delegate and script message handler, one object for both.
    private static unsafe nint CreateDelegateClass()
    {
        var cls = objc_allocateClassPair(Class("NSObject"), "DendronWindowDelegate", 0);
        class_addMethod(cls, Sel("userContentController:didReceiveScriptMessage:"),
            (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&DidReceiveScriptMessage, "v@:@@");
        class_addMethod(cls, Sel("windowWillClose:"),
            (nint)(delegate* unmanaged<nint, nint, nint, void>)&WindowWillClose, "v@:@");
        objc_registerClassPair(cls);
        return cls;
    }

    // Answers requests for dendron://app/... from the page's files in memory.
    private static unsafe nint CreateSchemeHandlerClass()
    {
        var cls = objc_allocateClassPair(Class("NSObject"), "DendronSchemeHandler", 0);
        class_addProtocol(cls, objc_getProtocol("WKURLSchemeHandler"));
        class_addMethod(cls, Sel("webView:startURLSchemeTask:"),
            (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&StartSchemeTask, "v@:@@");
        class_addMethod(cls, Sel("webView:stopURLSchemeTask:"),
            (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&StopSchemeTask, "v@:@@");
        objc_registerClassPair(cls);
        return cls;
    }

    // Everything is answered at once, so there is never a task left to stop.
    [UnmanagedCallersOnly]
    private static void StopSchemeTask(nint self, nint selector, nint webView, nint task)
    {
    }

    [UnmanagedCallersOnly]
    private static void StartSchemeTask(nint self, nint selector, nint webView, nint task) =>
        Guard(() =>
        {
            var url = Send(Send(task, Sel("request")), Sel("URL"));
            var found = _current?._content is { } content && content.TryGet(Text(Send(url, Sel("path"))) ?? "", out var bytes, out var type)
                ? (bytes, type)
                : default;

            // An HTTP response, so that fetch and XMLHttpRequest see a status and headers.
            var status = found.type is null ? 404 : 200;
            if (found.type is null) found = ([], "text/plain");
            var contentType = PageContent.IsText(found.type) ? $"{found.type}; charset=utf-8" : found.type;
            var headers = Send(Class("NSDictionary"), Sel("dictionaryWithObject:forKey:"),
                ObjC.String(contentType), ObjC.String("Content-Type"));
            var response = Send(Send(Class("NSHTTPURLResponse"), Sel("alloc")),
                Sel("initWithURL:statusCode:HTTPVersion:headerFields:"), url, status, ObjC.String("HTTP/1.1"), headers);
            Send(response, Sel("autorelease"));

            Send(task, Sel("didReceiveResponse:"), response);
            unsafe
            {
                fixed (byte* data = found.bytes)
                    Send(task, Sel("didReceiveData:"),
                        Send(Class("NSData"), Sel("dataWithBytes:length:"), (nint)data, found.bytes.Length));
            }
            Send(task, Sel("didFinish"));
        });

    // A WKWebView that can edit its context menu just before it opens.
    private static unsafe nint CreateWebViewClass()
    {
        var cls = objc_allocateClassPair(Class("WKWebView"), "DendronWebView", 0);
        class_addMethod(cls, Sel("willOpenMenu:withEvent:"),
            (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&WillOpenMenu, "v@:@@");
        objc_registerClassPair(cls);
        return cls;
    }

    // Reloading would replace the page with an empty one: it was loaded from a string,
    // and everything C# rendered into it would be gone.
    [UnmanagedCallersOnly]
    private static void WillOpenMenu(nint self, nint selector, nint menu, nint openEvent)
    {
        SendSuper(new Super(self, Class("WKWebView")), selector, menu, openEvent);
        Guard(() =>
        {
            for (var i = Send(menu, Sel("numberOfItems")) - 1; i >= 0; i--)
            {
                var item = Send(menu, Sel("itemAtIndex:"), i);
                if (Text(Send(item, Sel("identifier"))) == "WKMenuItemIdentifierReload")
                    Send(menu, Sel("removeItemAtIndex:"), i);
            }

            // Reload had a separator after it, which would otherwise show as a blank menu.
            while (Send(menu, Sel("numberOfItems")) > 0 && IsSeparator(menu, 0))
                Send(menu, Sel("removeItemAtIndex:"), 0);
            while (Send(menu, Sel("numberOfItems")) is var count && count > 0 && IsSeparator(menu, count - 1))
                Send(menu, Sel("removeItemAtIndex:"), count - 1);
        });
    }

    // BOOL comes back in the low byte only.
    private static bool IsSeparator(nint menu, nint index) =>
        (Send(Send(menu, Sel("itemAtIndex:"), index), Sel("isSeparatorItem")) & 0xFF) != 0;

    [UnmanagedCallersOnly]
    private static void DidReceiveScriptMessage(nint self, nint selector, nint controller, nint message) =>
        Guard(() =>
        {
            if (Text(Send(message, Sel("body"))) is { } body) _current?.Received(body);
        });

    [UnmanagedCallersOnly]
    private static void WindowWillClose(nint self, nint selector, nint notification) =>
        Guard(() => _current?.Closed());

    // An exception that reaches native code would kill the process.
    private static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Dendron.WkWebView: {ex}");
        }
    }
}
