# Arbor

A small, command-oriented C# ↔ DOM framework for desktop WebView applications.

```csharp
using Arbor.WkWebView; // or Arbor.WebView2, Arbor.Photino

var app = new ArborWindow("Hello", 500, 300, """<button id="go">Go</button><div id="status"></div>""");

app.Ui["#go"].OnClick += _ => app.Ui["#status"].Text = "Clicked";

app.Run(); // call from an [STAThread] Main
```

## Status

Roadmap phases 0–5 (see [PLAN.md](PLAN.md)) are done. Phase 5 measured batching and deferred it
([details](docs/batching.md)).

Phase 6 (native hosts): `Arbor.WkWebView` works on macOS. `Arbor.WebView2` is written and
compiles, but **has never been run on Windows**. The last Windows run was on Photino with the
Phase 4 code, where both demos' self-tests passed.

## Run

Needs the .NET 10 SDK or later.

```bash
dotnet run --project samples/Arbor.CounterDemo
```

```bash
dotnet run --project samples/Arbor.SvgChessDemo
```

The samples use `Arbor.WkWebView` on macOS and `Arbor.WebView2` on Windows; add `-- --photino`
to use Photino instead. WebView2 needs the WebView2 Runtime, which Windows 11 includes.

Add `-- --selftest` to either demo: it opens the window, drives it, prints the checks and exits
with 0 or 1. Don't click in the window while it runs.

## Layout

| Path | Contents |
| --- | --- |
| `src/Arbor.Core` | `Dom`, `DomElement`, `IWebViewHost`, the JavaScript runtime (`arbor.js`) |
| `src/Arbor.WkWebView` | `ArborWindow` on the native macOS WebView, no third-party packages |
| `src/Arbor.WebView2` | `ArborWindow` on WebView2 in a plain Win32 window |
| `src/Arbor.Photino` | `ArborWindow` on Photino |
| `src/Shared` | script execution over string messages, compiled into each host |
| `samples` | Counter/theme demo and SVG chessboard |
| `samples/Arbor.BatchBenchmark` | Phase 5 measurements |
| `docs` | [Architecture](docs/architecture.md), [protocol](docs/protocol.md), [errors](docs/error-handling.md), [batching](docs/batching.md), [hosts](docs/host-investigation.md), [tradeoffs](docs/design-tradeoffs.md), [lessons](docs/lessons-learned.md) |

## Using it

- `ui["selector"]` acts on the **first** match of a CSS selector.
- `Text`, `Html`, `Hidden`, `Enabled` are write-only. `GetAttributeAsync` reads an attribute
  (only after `Ready`).
- `OnClick`, `OnInput`, `OnChange`, `OnKeyDown`, `OnKeyUp`, or `On(type, handler)`.
  For async handlers use `On(type, async e => ...)`, not `+=` (which would be `async void`).
- Render the initial UI in `ui.Ready`. Commands issued earlier are held until then.
- Subscribe to `ui.Error` to see failed commands and handler exceptions (default: stderr).
- `Html` is not sanitized. Encode anything you did not generate.
