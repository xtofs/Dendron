# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

Items from [docs/web-practices.md](docs/web-practices.md) (investigated 2026-12-17 on macOS only;
`data-*` and the page-side features work). Decided 2026-12-17 to tackle them after a 0.1 release
to nuget (step 4 of [Phase 9.5](PLAN.md)), in this order:

## Navigation policy

**Status:** not started. A link click, a form submit without `preventDefault()` or `window.open`
replaces the page (tested with a link to `dendron://app/data.json`: handlers and bridge state
are gone) or does nothing. In both hosts: allow `dendron://app/`, send `http(s)` to the system
browser, block the rest. One stray link ends an app today, so this comes first.

## Property access and focus

**Status:** not started. `GetAttributeAsync("value")` returns the attribute, not what the user
typed; nothing sets `checked`; `focus()`, `select()`, `scrollIntoView()`, `showModal()` and
`showPopover()` cannot be called; `SetAttribute("style", ...)` replaces the whole style. Add
`GetPropertyAsync`/`SetProperty` (or `Checked` and `Value` reads), `Focus`, and `SetStyle` over
`style.setProperty`, so that custom properties work. Possibly `SetData("userId", v)`.

## OnSubmit and event fields

**Status:** not started. A form's `submit` event does not reach C#. Add it with the form's
fields in `Data`. Check what the generic `On("...")` path fills in `DomEvent` for events such as
`focus`, `blur`, `pointerdown`, `dblclick`, `contextmenu`, `drop` and `toggle`.

## JavaScript dialogs

**Status:** not started. On macOS `confirm()` answers false and `prompt()` null, and `alert()`
shows nothing, because WKWebView needs a UI delegate. WebView2 shows its own (to verify).
Implement the delegate, or document that the dialogs are not to be used.

## Web practices on Windows

**Status:** not started. Run `experiments/web-practices` on the Windows host (add it to
`scripts/test-windows.ps1`) and record where it differs from macOS in
[docs/web-practices.md](docs/web-practices.md). Better before the navigation policy is written,
so that the policy is checked against both hosts.

## Linux support

**Status:** after the origin item above; Linux is not a priority (2026-12-16). Investigated 2026-12-16. A probe in a Linux container shows a native host is feasible;
see [docs/linux-investigation.md](docs/linux-investigation.md). Next: write `Dendron.WebKitGtk`, as step 2 of
[Phase 9.5](PLAN.md).

Removing `Arbor.Photino` (2026-12-16) left no Linux host. Two ways back:

- A native `Dendron.WebKitGtk` in the style of the other two hosts: P/Invoke, no third-party
  package.
- Restore `Arbor.Photino` from git history. Less to write, but its differences (no `Run` return
  on close, the runtime inlined into a copy of the page) come with it.
