# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

## Serve the page from a real origin, not `file://`

**Status:** next, ahead of Linux support (decided 2026-12-16). Not started.

Both hosts load the page from a `file://` URL. A web developer's first move is to reference a
separate file, and some of those references fail there. A `<link rel="stylesheet">` works, but
`<use href="pieces.svg#white-king">` draws nothing in WKWebView (tested on macOS; not tried on
WebView2, which is Chromium and is expected to be at least as strict), because an external `<use>`
must be same-origin and `file://` pages are not. The chess demo works around it by putting the
sprite sheet in the page once (`ChessApp.LoadSprites`).

The fix is one custom scheme on both hosts, for example `dendron://app/index.html`, so the
developer writes the same URLs everywhere. WKWebView: a `WKURLSchemeHandler`. WebView2: a custom
scheme registration (`CoreWebView2CustomSchemeRegistration`) plus a `WebResourceRequested` handler;
whether the WebView2 version we reference has it is the first thing to check. A virtual host mapping
on Windows would work but gives different URLs from macOS, which is the trap to avoid.

Because Dendron answers every request, the pages can be served straight from the embedded
resources in memory. That removes `PageFiles.Extract` and the temp folder (and the cleanup
questions that came with it). The mapping from a path to bytes and a content type is written once in
`Dendron.Core`; each host only adapts it to its API. It also makes `fetch` and ES modules from the
page work. Things to keep: an easy way to edit pages without rebuilding (perhaps an optional
folder to serve from instead, for development), and devtools still showing the sources.

Cost: one more thing in each host, and a change to the loading path in `IWebViewHost`.

## Linux support

**Status:** after the origin item above; Linux is not a priority (2026-12-16). Investigated 2026-12-16. A probe in a Linux container shows a native host is feasible;
see [docs/linux-investigation.md](docs/linux-investigation.md). Next: write `Dendron.WebKitGtk`, as step 2 of
[Phase 9.5](PLAN.md).

Removing `Arbor.Photino` (2026-12-16) left no Linux host. Two ways back:

- A native `Dendron.WebKitGtk` in the style of the other two hosts: P/Invoke, no third-party
  package.
- Restore `Arbor.Photino` from git history. Less to write, but its differences (no `Run` return
  on close, the runtime inlined into a copy of the page) come with it.
