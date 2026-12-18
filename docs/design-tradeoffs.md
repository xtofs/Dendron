# Design tradeoffs

| Decision | Gain | Cost |
| --- | --- | --- |
| `Text`/`Html`/`Hidden`/`Enabled` are write-only (PLAN.md first showed `get; set;`; changed with the project owner's agreement, 2026-12-15) | No blocking round trip, no UI-thread deadlock, no C# copy of DOM state | Cannot read them back. Add `GetTextAsync` and friends if an application needs it. |
| Setters are fire-and-forget | Reads like the plan's examples | Failures arrive later through `Dom.Error` with `op` and selector, but no C# stack trace |
| Single element per selector | Matches the plan's initial assumption | `ui.Query(".player").AddClass(...)` changes only the first player |
| `DomElement.Html` takes `Html`, not `string`; `SetHtml`, `AppendHtml` take an interpolated string or `Html`; `Html($"...")` is a function, not the type as handler ([why](html-handler.md)) | Values in `$"..."` are escaped, and a plain string cannot reach the page by accident | Markup from elsewhere needs `Html.Raw`; the escaping does not cover scripts, styles or URLs |
| Delegated events | Survive `Html` replacement; no re-wiring | `focus`, `mouseenter` and other non-delegating cases need thought if added |
| Handlers run sequentially off the UI thread | No races between handlers | One slow handler queues the rest |
| Commands held until ready | Safe to call from `Main` | Reads are not held; use them after `Ready` |
| Scripts evaluated with `eval` in the host shim | Needed for execute/evaluate | A page Content-Security-Policy without `unsafe-eval` breaks it |
| WKWebView through runtime P/Invoke, not the `macos` workload | Plain `net10.0`, no dependencies | Hand-written declarations; a wrong one crashes instead of failing to compile |
| WebView2 in a Win32 window through P/Invoke | Plain `net10.0`, same shape as the macOS host | Window behaviour (DPI, focus, resize) is ours to get right |
| `Directory.Build.targets` drops the WebView2 package's WPF and WinForms references | Clean build | An application outside this repository sees MSB3277 warnings unless it does the same |
| One window per process in the native hosts | Simple callbacks and shutdown | Needs rework for multi-window applications |
| Embedded pages are written to disk and loaded as `file:` | Each host's built-in loading; relative links just work | `fetch` and ES modules are restricted on `file:` pages |
| One fixed page folder per application, not one per run | No clean-up logic, stable paths | Two different versions of an application running at once share it |

Batching is explicit only: updates of several commands outside `ui.Batch()` can be drawn half
applied ([batching](batching.md)).

Not addressed, on purpose: typed APIs, state synchronization.
