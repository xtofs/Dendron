# Arbor

A small, command-oriented C# ↔ DOM framework for desktop WebView applications.

```csharp
var app = new ArborWindow("Hello", 500, 300, """<button id="go">Go</button><div id="status"></div>""");

app.Ui["#go"].OnClick += _ => app.Ui["#status"].Text = "Clicked";

app.Run(); // call from an [STAThread] Main
```

## Status

Roadmap phases 0–4 (see [PLAN.md](PLAN.md)) are implemented and checked on macOS (Apple silicon).
Both demos' self-tests also pass on Windows. Phase 5 onwards is not started.

## Run

Needs the .NET 10 SDK or later.

```bash
dotnet run --project samples/Arbor.CounterDemo
```

```bash
dotnet run --project samples/Arbor.SvgChessDemo
```

Add `-- --selftest` to either: it opens the window, drives it, prints the checks and exits
with 0 or 1. Don't click in the window while it runs.

## Layout

| Path | Contents |
| --- | --- |
| `src/Arbor.Core` | `Dom`, `DomElement`, `IWebViewHost`, the JavaScript runtime (`arbor.js`) |
| `src/Arbor.Photino` | `ArborWindow` and the Photino implementation of `IWebViewHost` |
| `samples` | Counter/theme demo and SVG chessboard |
| `docs` | [Architecture](docs/architecture.md), [protocol](docs/protocol.md), [errors](docs/error-handling.md), [hosts](docs/host-investigation.md), [tradeoffs](docs/design-tradeoffs.md), [lessons](docs/lessons-learned.md) |

## Using it

- `ui["selector"]` acts on the **first** match of a CSS selector.
- `Text`, `Html`, `Hidden`, `Enabled` are write-only. `GetAttributeAsync` reads an attribute
  (only after `Ready`).
- `OnClick`, `OnInput`, `OnChange`, `OnKeyDown`, `OnKeyUp`, or `On(type, handler)`.
  For async handlers use `On(type, async e => ...)`, not `+=` (which would be `async void`).
- Render the initial UI in `ui.Ready`. Commands issued earlier are held until then.
- Subscribe to `ui.Error` to see failed commands and handler exceptions (default: stderr).
- `Html` is not sanitized. Encode anything you did not generate.
