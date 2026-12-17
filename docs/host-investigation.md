# Hosts

## Conclusion

`IWebViewHost` as proposed in PLAN.md was enough for every phase and has not changed. Both native
hosts (WKWebView on macOS, WebView2 on Windows) implement it; the library has no reference to
either, and `DendronWindow.Create` is the only place that chooses. The real minimum a platform
must provide is:

1. send a string to the page,
2. receive a string from the page,
3. get the shim and runtime into the page at load.

`ExecuteScriptAsync` and `EvaluateScriptAsync` are derived from those (`src/Dendron/Shared/ScriptChannel.cs`).

## What the native WebViews offer

| Need | WebView2 | WKWebView |
| --- | --- | --- |
| Execute script | `ExecuteScriptAsync` | `evaluateJavaScript:completionHandler:` |
| Evaluate with result | returns JSON (reads report errors in the result, so this is enough) | completion handler, or reply by message |
| Page → C# | `chrome.webview.postMessage` + `WebMessageReceived` | `messageHandlers.<name>.postMessage` + `WKScriptMessageHandler` |
| Inject runtime | `AddScriptToExecuteOnDocumentCreatedAsync` | `WKUserScript` at document start |
| Threading | UI (STA) thread only | main thread only |

## Open costs

- **macOS:** reaching WKWebView from .NET means either the `macos` workload's bindings (ties the
  package to `net10.0-macos`) or Objective-C runtime P/Invoke. Completion-handler blocks are
  awkward with P/Invoke; returning results by message avoids them.
- **Windows:** needs a Win32 window and message loop, plus the WebView2 runtime.
- **Both:** `IWebViewHost` does not cover window creation, title, size, loading HTML or the run
  loop. Each host package must supply its own `DendronWindow`. That is most of the native work.

## What a new host must do

- run scripts in call order and accept calls from any thread;
- define `window.dendronHost.post(string)` before `DendronRuntime.Script` runs;
- fail or cancel pending evaluations when the window closes;
- ideally, report exceptions from `ExecuteScriptAsync` scripts as protocol `error` messages.

## Phase 6: what the WKWebView host showed

- Objective-C runtime P/Invoke works from plain `net10.0`: no `macos` workload, no NuGet package.
- No Objective-C blocks were needed. Results return as messages (`src/Dendron/Shared/ScriptChannel.cs`).
- Each `objc_msgSend` argument shape needs its own declaration (arm64 is not variadic there).
- The runtime is injected with `WKUserScript`, so the HTML is left untouched.
- Scripts are queued to the main thread with `dispatch_async_f`, so setters never block.
- `IDendronWindow` (`Ui`, `Host`, `Run`) was added to the library so applications can swap hosts.
- An application needs a menu: without an Edit menu, Cmd+C and Cmd+V do nothing.
- Closing the window stops the run loop, so `Run()` returns.
- The context menu's Reload emptied the page (it was loaded from a string). The host subclasses
  `WKWebView` and removes the item in `willOpenMenu:withEvent:`.

## Phase 6: the WebView2 host

Written on macOS. On Windows, both demos' self-tests pass (reported by the project owner,
2026-12-16).

- Plain `net10.0` with a Win32 window through P/Invoke. No WinForms, WPF or `net10.0-windows`,
  so the shared samples reference it on every OS.
- Uses Microsoft's `Microsoft.Web.WebView2` package for the WebView itself.
- Envelopes go to the page with `PostWebMessageAsJson`, so no script is built per command.
- WebView2 starts asynchronously, so the constructor pumps messages until it is ready.
- A `SynchronizationContext` returns awaits to the window's thread, which owns the WebView.
- `NavigateToString` accepts at most 2 MB of HTML.
- Browser accelerator keys are off and Reload is removed from the context menu, so neither can
  reload away what C# rendered.
- The user data folder is under `%LOCALAPPDATA%`, not next to the executable.

### Checked by hand on Windows

Reported by the project owner, 2026-12-16: window sizing works, clicking updates the page,
Ctrl+C and Ctrl+V work, and no context menu appeared on right-click.

Not yet reported: sharpness on a scaled display, minimizing and restoring, and ending the process
with the close button and Alt+F4.

## Developer tools

`DendronWindow.Create` takes `developerTools`, a `DeveloperTools` (`Never`, `WhenRequested`, `Always`); the default, `WhenRequested`, follows the environment variable `DENDRON_DEVTOOLS`. (Until 2026-12-17 it was a bool, off by default, and the demos took `--devtools`.) Checked on macOS 26.6 by reading the
settings and the items of a simulated right-click:

| Host | When on | Context menu off / on |
| --- | --- | --- |
| WKWebView | `developerExtrasEnabled` preference and, from macOS 13.3, `setInspectable:` | empty / Inspect Element |
| WebView2 | `AreDevToolsEnabled`; F12 calls `OpenDevToolsWindow` | not yet run |

- `developerExtrasEnabled` is not a documented WebKit API; it is set by key.
- `dendron.js` ends with `//# sourceURL=dendron.js`. WKWebView stack traces do not use it for
  injected scripts (they say `user-script:1`). Whether the inspector's source list does is
  unchecked.
- Windows: why the hand check saw no context menu is still unknown, hence F12.

## Loading a page from files

*Superseded 2026-12-17: see "Serving the page" in [architecture.md](architecture.md).* The hosts
first loaded the page from a `file://` URL (`loadFileURL:allowingReadAccessToURL:` on WKWebView,
`Navigate` on WebView2). That works for a stylesheet but not for an external `<use href>`, which
must be same-origin; WKWebView drew no pieces. A virtual host name on WebView2 alone would have
given the two systems different URLs, so both now use one custom scheme.

