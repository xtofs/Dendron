# Dendron

A small, command-oriented C# ↔ DOM framework for desktop WebView applications.

*Called Arbor until 2026-12-16. Commit messages, and the commit hashes that the docs cite, use the old name.*

```csharp
using Dendron;

var app = DendronWindow.Create("Hello", 500, 300, """<button id="go">Go</button><div id="status"></div>""");

app.Ui["#go"].OnClick += _ => app.Ui["#status"].Text = "Clicked";

app.Run(); // call from an [STAThread] Main
```

## Install

```bash
dotnet add package Dendron
```

The package is described in [packaging/README.md](packaging/README.md); how it is released in [docs/releasing.md](docs/releasing.md).

## Status

Roadmap phases 0–5 (see [PLAN.md](PLAN.md)) are done. Phase 5 measured batching and deferred it;
it was added in Phase 7 ([details](docs/batching.md)).

Phase 6 (native hosts): a WKWebView host works on macOS and a WebView2 host on Windows,
where both demos' self-tests pass and the basics have been checked by hand
([details](docs/host-investigation.md)).

Phase 7 (real application): a diagram editor, whose self-tests pass on macOS and Windows
([findings](docs/phase-7.md)).

Phase 8 (typed APIs): the selector API stays
([findings and recommendation](docs/phase-8.md)).

## Run

Needs the .NET 10 SDK or later.

```bash
dotnet run --project samples/Dendron.CounterDemo
```

```bash
dotnet run --project samples/Dendron.SvgChessDemo
```

```bash
dotnet run --project samples/Dendron.DiagramDemo
```

The samples use the WKWebView host on macOS and the WebView2 host on Windows. WebView2 needs the
WebView2 Runtime, which Windows 11 includes. There is no Linux host at present (see
[TODO.md](TODO.md)).

Add `-- --selftest` to a demo: it opens the window, drives it, prints the checks and exits
with 0 or 1. Don't click in the window while it runs. The diagram editor
also takes `-- --measure`, which times drags and re-renders.

## Layout

| Path | Contents |
| --- | --- |
| `src/Dendron` | the one assembly, `Dendron.dll`: `Core` (`Dom`, `DomElement`, `IWebViewHost`, the JavaScript runtime `dendron.js`), `Shared` (script execution over string messages, window state) and one host: `MacOS` (the native macOS WebView, no third-party packages) or `Windows` (WebView2 in a plain Win32 window). `DendronHost` picks the host and defaults to the system building. |
| `packaging`, `scripts/pack.ps1` | the NuGet package: one `Dendron.dll` per system under `runtimes/`, and a reference assembly ([details](docs/packaging.md)) |
| `samples` | Counter/theme demo, SVG chessboard and diagram editor; their HTML and CSS are in each `ui` folder |
| `samples/Dendron.BatchBenchmark` | Phase 5 measurements |
| `tests` | Unit tests: `dotnet test tests/Dendron.Core.Tests`. `tests/Packaging` is an app that uses the package; `scripts/check-package.ps1` packs and runs it. |
| `experiments` | `web-practices` probes which web features work ([results](docs/web-practices.md)); prototypes behind [typed APIs](docs/phase-8.md) and the [HTML handler](docs/html-handler.md), not part of the solution |
| `docs` | [Architecture](docs/architecture.md), [protocol](docs/protocol.md), [errors](docs/error-handling.md), [batching](docs/batching.md), [hosts](docs/host-investigation.md), [tradeoffs](docs/design-tradeoffs.md), [lessons](docs/lessons-learned.md) |

## Pages in files

Put `index.html`, stylesheets and images in a `ui` folder and embed them:

```xml
<EmbeddedResource Include="ui/**" LogicalName="ui/%(RecursiveDir)%(Filename)%(Extension)" WithCulture="false" />
```

```csharp
var app = DendronWindow.Create("Hello", 500, 300, PageContent.FromEmbedded(typeof(Program).Assembly));
```

The window answers the page's requests itself, from memory, as `dendron://app/index.html`. Nothing
is written to disk, and relative links (`app.css`, `pieces.svg#white-king`, `fetch("data.json")`)
work the same on macOS and Windows, because they share one origin. A page that was loaded from a
`file://` URL could not do the last two. Keep `<meta charset="utf-8">` in the page.
A page that fits in a string can still be passed as one.

To edit the files without rebuilding, `PageContent.FromFolder("ui")` reads them from disk on every
request. The samples do this when `DENDRON_UI` names a folder, for example
`DENDRON_UI=samples/Dendron.CounterDemo/ui dotnet run --project samples/Dendron.CounterDemo`,
and a restart shows the change.

## Testing on Windows

```powershell
powershell -ExecutionPolicy Bypass -File scripts\test-windows.ps1
```

Builds, runs the three self-tests and the timings, writes `test-results/windows.txt` (with whether the machine is on battery, which slows the timings), then
commits that file alone and pushes it. `-NoPush` keeps it local; `-SkipMeasure` leaves out the
timings. Leave the mouse and keyboard alone while the windows are open.

## Developer tools

By default the page can be inspected only when the environment variable `DENDRON_DEVTOOLS` is `1` or `true`;
then right-click the page and choose Inspect (F12 opens them on Windows, not yet tried). The
`developerTools` argument of `DendronWindow.Create` changes that: `DeveloperTools.Never` ignores the
variable, `DeveloperTools.Always` turns the tools on.

```bash
DENDRON_DEVTOOLS=1 dotnet run --project samples/Dendron.CounterDemo
```

```csharp
var app = DendronWindow.Create("Hello", 500, 300, page, developerTools: DeveloperTools.Never);
```

Reload, from the
tools or a menu, loses everything C# rendered into the page.

## Window size and position

A window opens where it was closed last, and the constructor's width and height are only the
first-run default. It is kept in one line of text, `window.txt`, in the application's local data
folder (`~/Library/Application Support/<app>` on macOS, `%LOCALAPPDATA%\<app>` on Windows).
A missing or unreadable file, or a position on no monitor, falls back to the default. Pass
`rememberBounds: false` to turn it off. The demos do not read or write it with `--selftest` or
`--measure`.

## Using it

- `ui["selector"]` acts on the **first** match of a CSS selector.
- `using (ui.Batch()) { ... }` sends several commands together, so that no frame shows only some
  of them.
- `Text`, `Html`, `Value`, `Hidden`, `Enabled` are write-only. `GetAttributeAsync` reads an attribute
  (only after `Ready`).
- `OnClick`, `OnInput`, `OnChange`, `OnKeyDown`, `OnKeyUp`, or `On(type, handler)`.
  For async handlers use `On(type, async e => ...)`, not `+=` (which would be `async void`).
- Render the initial UI in `ui.Ready`. Commands issued earlier are held until then.
- Subscribe to `ui.Error` to see failed commands and handler exceptions (default: stderr).
- `Html` takes an interpolated string and escapes its values: `ui["#x"].Html = $"<b>{name}</b>";`.
  They are safe as element text and in quoted attributes, not in `<script>`, `<style>`, URLs,
  event attributes or unquoted attributes. Nothing is sanitized: `Html.Raw(markup)` goes in as
  it is ([details](docs/html-handler.md)).
