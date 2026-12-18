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

## Localized numbers and dates

Everything the two interpolation handlers format is invariant, which is right for SVG, attribute values
and form values but wrong for text a person reads: a price shows as `1234.50`, not `1.234,50`. Today an
application formats such a value itself and inserts the resulting string, which is shown as it is.
A deliberate way to ask for the current culture would be better, for example a `Localized(value)`
wrapper or a culture on the page. Decide the shape once an application needs it.

## Reload

There is no way to reload the page of a running window. With `PageContent.FromFolder` that would make
editing HTML and CSS a save-and-look loop. A `Reload()` on the window, perhaps bound to F5 when
`DeveloperTools` are on, would do it. A reload drops everything C# drew, so it should raise
`Ready` again for the application to draw its state.

## Linux support

**Status:** not a priority (2026-12-16), and after the 0.1 release. Investigated 2026-12-16. A probe in a Linux container shows a native host is feasible;
see [docs/linux-investigation.md](docs/linux-investigation.md). Next: write the host, as step 2 of
[Phase 9.5](PLAN.md).

The first host (Photino) was removed on 2026-12-16 and left no Linux host. The decision is a native
host in the style of the other two: P/Invoke, no third-party package, a `Linux` folder in `src/Dendron`.
