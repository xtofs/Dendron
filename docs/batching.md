# Batching

**Added 2026-12-16** as `ui.Batch()`, after Phase 7 showed half-updated frames while dragging on
WebView2 ([findings](phase-7.md)). The design is below. The Phase 5 recommendation and
measurements that follow are kept as they were. The Photino host was removed on 2026-12-16; the
benchmark now runs on the native hosts.

## Phase 5 recommendation

**Do not add batching to Dendron yet.** At the size of the demos it makes no measurable
difference. If Phase 7 shows a need, add the explicit form described below.

**Decision (project owner, 2026-12-15): deferred.** Revisit with evidence from Phase 7.

## Measurements

```bash
dotnet run -c Release --project samples/Dendron.BatchBenchmark
```

macOS 26.6.2, Apple silicon, Photino, 100 runs per row. Each run sets the text of N elements.

- **applied ms:** median time until the page has applied all N.
- **split:** share of runs whose changes landed in more than one animation frame, so that a
  half-updated screen could have been painted.

| N | one script per command (today) | explicit batch | flush when idle | next frame (JS) | flush every 16 ms |
| --- | --- | --- | --- | --- | --- |
| 1 | 0.94 | 1.02 | 1.04 | 8.55 | 19.35 |
| 5 | 1.19 | 0.99 | 1.00 | 8.59 | 19.39 |
| 20 | 1.38 | 1.00 | 1.05 | 8.58 | 19.46 |
| 100 | 4.05 (4% split) | 1.38 | 1.52 | 8.58 | 19.96 |
| 1000 | 23.45 (86% split) | 5.22 | 7.03 (2% split) | 8.61 | 23.60 |

Splits are 0% where not shown.

What this says:

- A command costs about 0.017 ms. A chess move is five or six commands.
- Batching starts to matter around 100 commands per interaction, and clearly matters at 1000.
- An explicit batch is the fastest and was never split.
- "Flush when idle" is nearly as good, but its boundaries are accidental: 1000 commands went
  out as about 78 scripts, so it guarantees nothing about what appears together.
- Both frame-based forms add delay and were not faster at any size. A page that is not being
  drawn may also stop running animation frames, which would stall commands (not tested).

Limits: one machine, text updates on a small page, and frame splitting is inferred from
`requestAnimationFrame`, not from captured pixels. **Windows is not measured**; WebView2 may
cost more per command, so run the benchmark there before relying on these numbers.

## On the native macOS host (Phase 6)

Same benchmark, `Dendron.WkWebView`, applied ms:

| N | one script per command | explicit batch |
| --- | --- | --- |
| 1 | 0.92 | 0.93 |
| 5 | 1.00 | 0.94 |
| 20 | 1.24 | 1.03 |
| 100 | 2.40 | 1.31 |
| 1000 | 19.72 (1% split) | 11.26 |

Setters return much sooner than under Photino (1.2 ms against 16.7 ms for 1000), because
scripts are queued and the caller does not wait for the UI thread. Unbatched updates almost
never split across frames. The case for batching is weaker on this host. The tables above
were measured on Photino (`--photino`).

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
