# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

## Linux support

**Status:** started 2026-12-16. A probe in a Linux container shows a native host is feasible;
see [docs/linux-investigation.md](docs/linux-investigation.md). Next: write `Dendron.WebKitGtk`, as step 2 of
[Phase 9.5](PLAN.md).

Removing `Arbor.Photino` (2026-12-16) left no Linux host. Two ways back:

- A native `Dendron.WebKitGtk` in the style of the other two hosts: P/Invoke, no third-party
  package.
- Restore `Arbor.Photino` from git history. Less to write, but its differences (no `Run` return
  on close, the runtime inlined into a copy of the page) come with it.

## Serve the page from a real origin, not `file://`

**Status:** noted 2026-12-16, probably not worth doing yet.

Both hosts load the page from a `file://` URL. A web developer's first move is to reference a
separate file, and some of those references fail there. A `<link rel="stylesheet">` works, but
`<use href="pieces.svg#white-king">` draws nothing in WKWebView (tested on macOS; not tried on
WebView2, which is Chromium and is expected to be at least as strict), because an external `<use>`
must be same-origin and `file://` pages are not. The chess demo works around it by putting the
sprite sheet in the page once (`ChessApp.LoadSprites`).

A fix would be a real origin: a virtual host mapping in WebView2
(`SetVirtualHostNameToFolderMapping`) and a custom URL scheme handler in WKWebView
(`WKURLSchemeHandler`). That would also make `fetch` and ES modules from the page folder work.
Cost: one more thing in each host, and in `IWebViewHost`'s loading path. Revisit if a second
sample runs into a `file://` limit, or when the packaging in Phase 9.5 touches the hosts.
