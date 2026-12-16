# Phase 0.5: host abstraction

## Conclusion

`IWebViewHost` as proposed in PLAN.md is enough for Phases 1–3. Nothing was added to it.
Arbor.Core has no Photino reference, so targeting native WebViews looks feasible.

**Update, Phase 6:** `Arbor.WkWebView` is built and needed no change to `IWebViewHost`
`Arbor.WebView2` is written and needed no change either, but has not been run (see the end of
this page).

## What Photino showed

Photino has `SendWebMessage` and a message-received callback, and no script execution or
evaluation. `PhotinoHost` builds both on messaging (about 100 lines). So the real minimum a
platform must provide is:

1. send a string to the page,
2. receive a string from the page,
3. get the shim and runtime into the page at load.

`ExecuteScriptAsync` / `EvaluateScriptAsync` can be derived from those. The interface is kept
as planned because native WebViews offer script execution directly.

## Native candidates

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
  awkward with P/Invoke; returning results by message, as `PhotinoHost` does, avoids them.
- **Windows:** needs a Win32 window and message loop, plus the WebView2 runtime.
- **Both:** `IWebViewHost` does not cover window creation, title, size, loading HTML or the run
  loop. Each host package must supply its own `ArborWindow`. That is most of the native work.

## What a new host must do

- run scripts in call order and accept calls from any thread;
- define `window.arborHost.post(string)` before `ArborRuntime.Script` runs;
- fail or cancel pending evaluations when the window closes;
- ideally, report exceptions from `ExecuteScriptAsync` scripts as protocol `error` messages.

## Phase 6: what the WKWebView host showed

- Objective-C runtime P/Invoke works from plain `net10.0`: no `macos` workload, no NuGet package.
- No Objective-C blocks were needed. Results return as messages, using the same framing as
  Photino (`src/Shared/ScriptChannel.cs`).
- Each `objc_msgSend` argument shape needs its own declaration (arm64 is not variadic there).
- The runtime is injected with `WKUserScript`, so the HTML is left untouched.
- Scripts are queued to the main thread with `dispatch_async_f`, so setters never block.
- `IArborWindow` (`Ui`, `Host`, `Run`) was added to Arbor.Core so applications can swap hosts.
- An application needs a menu: without an Edit menu, Cmd+C and Cmd+V do nothing.
- Closing the window stops the run loop, so `Run()` returns (with Photino it does not).
- The context menu's Reload emptied the page (it was loaded from a string). The host subclasses
  `WKWebView` and removes the item in `willOpenMenu:withEvent:`.

## Phase 6: the WebView2 host

Written on macOS. It compiles and its injected script was checked in Node against a fake
`window.chrome.webview`; **none of the C# has run on Windows**.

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

### To verify on Windows

1. `dotnet run --project samples/Arbor.CounterDemo -- --selftest`
2. `dotnet run --project samples/Arbor.SvgChessDemo -- --selftest`
3. By hand: the window has the right size and is sharp on a scaled display; typing, Tab and
   Ctrl+C/V work; resizing, minimizing and restoring keep the page filling the window; the close
   button and Alt+F4 end the process; the right-click menu has no Reload.
