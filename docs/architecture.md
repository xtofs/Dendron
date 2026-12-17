# Architecture

```text
Application
  → Dom / DomElement        Dendron.Core    builds a command
  → dendron.apply({...})      Dendron.Core    one script per command
  → IWebViewHost            a host package carries it to the page
  → dendron.js                Dendron.Core    applies it to the DOM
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

## Window state

`DendronWindow(..., rememberBounds: true)` is on by default. The line of text is whatever the host
needs, and `src/Shared/WindowState.cs` only reads and writes it (best effort, compiled into each
host like `ScriptChannel`):

- macOS keeps AppKit's own frame string (`stringWithSavedFrame`), restored with
  `setFrameFromString:`. Saved on `windowWillClose:`, but not while zoomed, minimized or full
  screen, so the file keeps the last normal bounds. If the restored window is on no screen the
  default is put back.
- Windows keeps `left top right bottom maximized` from `GetWindowPlacement`, which reports the
  restored bounds of a maximized or minimized window. Saved on `WM_DESTROY`. Restored with
  `SetWindowPlacement` if the rectangle touches a monitor and is at least 200 by 150. These are
  work-area coordinates, which is what both calls use.
- One window per process, so the file is named for the application, not the window.
- Tried on macOS only: first run, restore, a round trip, an off-screen seed and a garbage file.
