# Modern web practices: what works, what the API lacks

2026-12-17, macOS (WKWebView). Probe: `experiments/web-practices` (`dotnet run`), a page served
as `dendron://app/` and about forty checks, each printed as `ok` or `NO`. **Not yet run on
Windows/WebView2.** The question was whether things a web developer does first work in Dendron
apps, and where the C# API, rather than the bridge, is the limit.

## Works, with nothing to add

- **`data-*` attributes**, all ways round: `SetAttribute("data-user-id", ...)` shows in `dataset`;
  `GetAttributeAsync("data-x")`; selectors such as `[data-state=on]` and `#list li[data-id="2"]`;
  CSS rules on `[data-state]`; and every event carries the element's whole `dataset` in
  `DomEvent.Data` with camelCase keys (`data-user-id` arrives as `userId`). Values stay strings, so
  `data-json='{"x":1}'` is parsed by the application.
- **The engine**, with no bridge involved: `<dialog>.showModal()`, `popover` and `showPopover()`,
  `<template>`, custom elements, ES modules (`<script type=module src>` and `import()` of a
  `dendron://app/...` URL), `fetch` of a file, `localStorage` (also across restarts), IndexedDB,
  CSS nesting, `:has()`, `color-mix`, container queries, `@layer`, custom properties,
  `structuredClone`, `crypto.randomUUID`, `ResizeObserver`/`IntersectionObserver`,
  `element.animate`, drag-and-drop events, `FormData`, `prefers-color-scheme`.
  Page script that does these works; only calling them *from C#* needs API (below).
- `<details open>` via `SetAttribute("open", "")`.

## Gaps in the C# API (the bridge is fine)

| Practice | Today | Possible addition |
| --- | --- | --- |
| Read what the user typed or ticked | `GetAttributeAsync("value")` returns the attribute (`start`), not the property (`typed`) | `GetValueAsync`, or a general `GetPropertyAsync(name)`; `DomEvent.Value`/`Checked` already cover events |
| Checkbox state, `selected`, `indeterminate` | only the default via the attribute | `Checked` setter, or `SetProperty` |
| `focus()`, `select()`, `scrollIntoView()`, `dialog.showModal()`, `showPopover()` | not possible | one command, `Call(method, args)`, or a few named ones (`Focus`) |
| Inline style, CSS custom property | `SetAttribute("style", ...)` replaces all of it | `SetStyle(name, value)` (`style.setProperty`, so `--accent` works) |
| `dataset` by camelCase name | spelled as `data-user-id` | `SetData("userId", v)`, mirroring `DomEvent.Data` |
| Form `submit` | page-side only; no `OnSubmit` | add `submit` (with `Data` from the form) next to the five events |
| Other events: `focus`, `blur`, `pointerdown/up/move`, `dblclick`, `contextmenu`, `drop`, `scroll`, `toggle` | `On("type", ...)` works for any name, but `DomEvent` carries only what the five known events need | check which fields the generic path fills; the diagram demo already uses `mousedown`-style events |
| Elements created later by `Html` | selectors are matched at event time, so handlers survive re-render (tested in Chess) | none |

## Gaps in the hosts (these matter more)

- **A link click replaces the page.** `<a href>` to anything the window can load navigates the
  window itself (tested with a link to `dendron://app/data.json`); the page, its handlers and
  `dendron.js` state are gone, and the bridge raises `NoMatch` on the next command. A link to a web
  address does the same, or shows an error page. An app wants the system browser instead. Both hosts
  need a navigation policy: allow `dendron://app/`, send `http(s)` to the system browser, block the rest.
- **`window.open` and `target=_blank` do nothing** (`window.open` returns null, no window). Same policy
  would send them to the system browser.
- **`confirm()` answers false and `prompt()` answers null on macOS**: WKWebView needs a UI delegate
  to show them. `alert()` returns at once and shows nothing. WebView2 shows its own dialogs
  (to verify). Either implement the delegate or document "do not use them".
- **Form default action.** A form without `preventDefault()` navigates to its action: same
  problem as links; the policy above catches it.
- Not probed: file input and drops, printing, the clipboard (`navigator.clipboard` exists; whether
  it may be used without a user gesture is host policy), text zoom, find in page, spell
  checking, accessibility (VoiceOver and Narrator reading `aria-*` set through `SetAttribute`).

## Suggested order

1. Navigation policy in both hosts (links, forms, `window.open`): without it one stray link ends an app.
2. A property read and write (`GetPropertyAsync`/`SetProperty`, `Checked`), `Focus`, `SetStyle`.
3. `OnSubmit`, and a check of the generic `On(...)` event fields.
4. A decision on JS dialogs.
5. Run the probe on Windows and add what differs here.
