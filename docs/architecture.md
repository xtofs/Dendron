# Architecture

```text
Application
  → Dom / DomElement        Arbor.Core    builds a command
  → arbor.apply({...})      Arbor.Core    one script per command
  → IWebViewHost            Arbor.Photino carries it to the page
  → arbor.js                Arbor.Core    applies it to the DOM
```

Events travel back: document listener → `window.arborHost.post` → `IWebViewHost.MessageReceived`
→ `Dom` queue → handler.

PLAN.md shows a command queue in this path. There is none yet: batching is Phase 5. The only
buffering is for commands issued before the page is ready.

## Responsibilities

| Piece | Knows about |
| --- | --- |
| `arbor.js` | selectors, commands, events. Not the host. |
| Host shim (in `PhotinoHost`) | how strings cross the boundary. Defines `window.arborHost.post`. |
| `Dom` | handler registry, readiness, dispatch. Not Photino. |
| `ArborWindow` | window, page loading, script injection. |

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
block them, and Arbor cannot call `preventDefault` (the page has moved on before C# runs).
