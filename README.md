# Arbor

A small, command-oriented C# ↔ DOM framework for desktop WebView applications.

```csharp
using Arbor.WkWebView; // or Arbor.Photino

var app = new ArborWindow("Hello", 500, 300, """<button id="go">Go</button><div id="status"></div>""");

app.Ui["#go"].OnClick += _ => app.Ui["#status"].Text = "Clicked";

app.Run(); // call from an [STAThread] Main
```

## Status

Roadmap phases 0–5 (see [PLAN.md](PLAN.md)) are done. Phase 5 measured batching and deferred it
([details](docs/batching.md)).

Phase 6 (native hosts) is half done: `Arbor.WkWebView` works on macOS; `Arbor.WebView2` is not
written, so Windows uses Photino. Both demos' self-tests passed on Windows with the Phase 4 code;
the changes since have not been run there.

## Run

Needs the .NET 10 SDK or later.

```bash
dotnet run --project samples/Arbor.CounterDemo
```

```bash
dotnet run --project samples/Arbor.SvgChessDemo
```

On macOS the samples use `Arbor.WkWebView`; add `-- --photino` to use Photino instead.

Add `-- --selftest` to either demo: it opens the window, drives it, prints the checks and exits
with 0 or 1. Don't click in the window while it runs.

## Layout

| Path | Contents |
| --- | --- |
| `src/Arbor.Core` | `Dom`, `DomElement`, `IWebViewHost`, the JavaScript runtime (`arbor.js`) |
| `src/Arbor.WkWebView` | `ArborWindow` on the native macOS WebView, no third-party packages |
| `src/Arbor.Photino` | `ArborWindow` on Photino |
| `src/Shared` | script execution over string messages, compiled into both hosts |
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
