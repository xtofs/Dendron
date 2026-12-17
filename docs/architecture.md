# Architecture

```text
Application
  → Dom / DomElement        library          builds a command
  → dendron.apply({...})      library          one script per command
  → IWebViewHost            the host for this system carries it to the page
  → dendron.js                library          applies it to the DOM
```

Events travel back: document listener → `window.dendronHost.post` → `IWebViewHost.MessageReceived`
→ `Dom` queue → handler.

PLAN.md shows a command queue in this path. Commands are queued only inside `ui.Batch()`
([batching](batching.md)) and before the page is ready.

## Responsibilities

| Piece | Knows about |
| --- | --- |
| `dendron.js` | selectors, commands, events. Not the host. |
| Host shim (`ScriptChannel.Shim`) | how strings cross the boundary. Defines `window.dendronHost.post`. |
| `Dom` | handler registry, readiness, dispatch. Not the host. |
| `DendronWindow` | window, page loading, script injection, remembering size and position. |

## Threading

- The WebView's UI thread only enqueues incoming messages.
- One loop runs `Ready` and event handlers **one at a time, in order**, awaiting async ones.
  Application state touched only from handlers needs no locks.
- A slow handler delays later events but does not freeze the window.
- Commands may be sent from any thread (timers, background work).

## Events

One capturing listener per event type sits on `document`. It matches registered selectors with
`closest()`. So a handler can be registered before its element exists, survives any `Html`
replacement, and one registration (`.square`) covers many elements. The handler learns which
element matched through `DomEvent.Id` and `DomEvent.Data`.

All matches are reported, one message per selector. `stopPropagation` in page markup does not
block them, and Dendron cannot call `preventDefault` (the page has moved on before C# runs).

## Serving the page

A page is a `PageContent`: the files embedded under `ui/` (or, for development, a folder read on
every request), found by path. `PageContent.cs` in `src/Dendron/Core` holds the path to bytes and
content type mapping once; the hosts only adapt it to their API and load `dendron://app/index.html`:

- macOS registers a `WKURLSchemeHandler` for `dendron` on the configuration, answering with an
  `NSHTTPURLResponse`. A plain `NSURLResponse` is enough for the page and for `<use>`, but
  `fetch` and `XMLHttpRequest` then see status 0 and no headers.
- Windows registers the scheme in the environment options (`HasAuthorityComponent`,
  `TreatAsSecure`) and answers `WebResourceRequested` for `dendron://app/*`. The registrations
  can only be given to the `CoreWebView2EnvironmentOptions` constructor; the property is null on a
  default-constructed object.
- Nothing is written to disk, so there is no temp folder to clean up, and relative links, `fetch`
  and an external `<use href="pieces.svg#...">` work the same on both systems. A page given as a
  string still has no such origin.
- Injected scripts (`dendron.js` and the host shim) are not served through the scheme: they have
  to run before the page's own scripts, whatever the page contains.

## Window state

`DendronWindow(..., rememberBounds: true)` is on by default. The line of text is whatever the host
needs, and `src/Dendron/Shared/WindowState.cs` only reads and writes it (best effort, part of the one assembly
like `ScriptChannel`):

- macOS keeps AppKit's own frame string (`stringWithSavedFrame`): `x y width height` in global
  screen coordinates, then the screen it was on. Only the frame is restored, with `setFrame:display:`.
  `setFrameFromString:` was tried first and puts a window that is not shown yet on the main
  screen, whatever screen the string names (found 2026-12-17 with a window closed on a second
  display). Saved on `windowWillClose:`, but not while zoomed, minimized or full screen, so the file
  keeps the last normal bounds. If the restored window is on no screen the default is put back.
- Windows keeps `left top right bottom maximized` from `GetWindowPlacement`, which reports the
  restored bounds of a maximized or minimized window. Saved on `WM_DESTROY`. Restored with
  `SetWindowPlacement` if the rectangle touches a monitor and is at least 200 by 150. These are
  work-area coordinates, which is what both calls use.
- One window per process, so the file is named for the application, not the window.
- Tried on macOS only: first run, restore, a round trip, an off-screen seed, a garbage file, and
  a window closed on the second of two displays (top-aligned, 1920 wide next to it).
