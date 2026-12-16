# Phase 0.5: host abstraction

## Conclusion

`IWebViewHost` as proposed in PLAN.md is enough for Phases 1–3. Nothing was added to it.
Arbor.Core has no Photino reference, so targeting native WebViews looks feasible.

The WebView2 and WKWebView notes below come from knowledge of their APIs.
**Neither bridge has been prototyped.**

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
