# Batching

**Added 2026-12-16** as `ui.Batch()`, after Phase 7 showed half-updated frames while dragging on
WebView2 ([findings](phase-7.md)). The design is below, after the measurements that led to it.

## History: the Phase 5 recommendation

Measured on the first host (Photino, since removed) and deferred on 2026-12-15: a command costs
about 0.017 ms, a chess move is five or six commands, and batching starts to matter around 100
commands per interaction (1000 unbatched updates took 23 ms and landed in more than one animation
frame in 86% of runs, against 5 ms for an explicit batch, never split). Flushing when idle was
nearly as fast but its boundaries are accidental, and the two frame-based forms were slower at
every size. Phase 7 then found the need on WebView2.

## Measurements on the native hosts

```bash
dotnet run -c Release --project samples/Dendron.BatchBenchmark
```

macOS 26.6.2, Apple silicon, WKWebView, 100 runs per row, each setting the text of N elements.
Applied ms is the median time until the page has applied all N:

| N | one script per command | explicit batch |
| --- | --- | --- |
| 1 | 0.92 | 0.93 |
| 5 | 1.00 | 0.94 |
| 20 | 1.24 | 1.03 |
| 100 | 2.40 | 1.31 |
| 1000 | 19.72 (1% split) | 11.26 |

Setters return at once, because scripts are queued and the caller does not wait for the UI
thread. Unbatched updates almost never split across frames on macOS, so the case for batching is
weaker there; on WebView2 it was clear (see [phase-7.md](phase-7.md)). Frame splitting is inferred
from `requestAnimationFrame`, not from captured pixels.

## Design

```csharp
using (ui.Batch())
{
    ui["#a"].Text = "A";
    ui["#b"].Text = "B";
} // sent here, as one script
```

| Question (PLAN.md, open question 2) | Answer |
| --- | --- |
| Explicit or automatic? | Explicit. It is the only form that says what belongs together. |
| Flush every frame? | No. |
| Do setters queue? | Only inside a batch. Otherwise they send at once, as today. |
| Async API? | No. Setters and `Dispose` stay synchronous. |
| Failures? | Each command still fails on its own and reports a `DomError`. No rollback. |

Rules:

- The batch belongs to the current async flow (`AsyncLocal`), so commands from other threads
  are not captured.
- Nested batches join the outermost one.
- A read inside a batch sends the queued commands first.
- `listen` and `unlisten` are not held: they change nothing that can be seen.
- Commands from a task that outlives the batch it was started in are sent at once.
- Leaving the block by exception still sends what was queued.
- `await` inside a batch delays everything queued before it; avoid it.
- Protocol: `dendron.apply` also accepts an array (version 3).

A later option, not built, is to batch each event handler automatically, since `Dom` knows where a handler
starts and ends. It changes when updates appear in long-running handlers (progress text would
not show until the end), so it needs real use cases first.

## Before reaching for a batch

Replacing one region with `Html` is already a single command. A view that needs hundreds of
separate setters can often render its markup instead.
