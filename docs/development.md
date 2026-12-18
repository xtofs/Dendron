# Developing Dendron

For people working on Dendron itself. Using it in an application is in the [README](../README.md).

*Called Arbor until 2026-12-16. Commit messages, and the commit hashes that the docs cite, use the old name.*

## Status

Roadmap phases 0–5 (see [PLAN.md](../PLAN.md)) are done. Phase 5 measured batching and deferred it;
it was added in Phase 7 ([details](batching.md)).

Phase 6 (native hosts): a WKWebView host works on macOS and a WebView2 host on Windows,
where both demos' self-tests pass and the basics have been checked by hand
([details](host-investigation.md)).

Phase 7 (real application): a diagram editor, whose self-tests pass on macOS and Windows
([findings](phase-7.md)).

Phase 8 (typed APIs): the selector API stays
([findings and recommendation](phase-8.md)).

## Run the samples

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
[TODO.md](../TODO.md)).

Add `-- --selftest` to a demo: it opens the window, drives it, prints the checks and exits
with 0 or 1. Don't click in the window while it runs. The diagram editor
also takes `-- --measure`, which times drags and re-renders.

## Repository layout

| Path | Contents |
| --- | --- |
| `src/Dendron` | the one assembly, `Dendron.dll`: `Core` (`Dom`, `DomElement`, `IWebViewHost`, the JavaScript runtime `dendron.js`), `Shared` (script execution over string messages, window state) and one host: `MacOS` (the native macOS WebView, no third-party packages) or `Windows` (WebView2 in a plain Win32 window). `DendronHost` picks the host and defaults to the system building. |
| `packaging`, `scripts/pack.ps1` | the NuGet package: one `Dendron.dll` per system under `runtimes/`, and a reference assembly ([details](packaging.md)) |
| `samples` | Counter/theme demo, SVG chessboard and diagram editor; their HTML and CSS are in each `ui` folder |
| `samples/Dendron.BatchBenchmark` | Phase 5 measurements |
| `tests` | Unit tests: `dotnet test tests/Dendron.Core.Tests`. `tests/Packaging` is an app that uses the package; `scripts/check-package.ps1` packs and runs it. |
| `experiments` | `web-practices` probes which web features work ([results](web-practices.md)); prototypes behind [typed APIs](phase-8.md) and the [HTML handler](html-handler.md), not part of the solution |
| `docs` | [Architecture](architecture.md), [protocol](protocol.md), [errors](error-handling.md), [batching](batching.md), [hosts](host-investigation.md), [tradeoffs](design-tradeoffs.md), [lessons](lessons-learned.md) |

## Testing on Windows

```powershell
powershell -ExecutionPolicy Bypass -File scripts\test-windows.ps1
```

Builds, runs the three self-tests and the timings, writes `test-results/windows.txt` (with whether the machine is on battery, which slows the timings), then
commits that file alone and pushes it. `-NoPush` keeps it local; `-SkipMeasure` leaves out the
timings. Leave the mouse and keyboard alone while the windows are open.

## Releasing

[docs/releasing.md](releasing.md) describes how a version reaches nuget.org.
