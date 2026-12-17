# Phase 7: validation with a diagram editor

Chosen 2026-12-16. Chess already covers clicks, targeted updates, re-rendering with `Html` and
SVG. A diagram editor with a property panel covers what chess never touches: continuous pointer
input, shapes that come and go, and forms kept in step with a model.

## The application

`samples/Dendron.DiagramDemo`, an SVG canvas beside a property panel:

- add rectangles and ellipses, select one, drag it, delete it (button or Delete key);
- connect two shapes with a line that follows them;
- edit the selected shape's label, position, size and colour in the panel; dragging updates the
  panel, and typing updates the canvas.

Not included: undo, saving, zoom and pan, multiple selection, resize handles.

## Rules

- No JavaScript in the application. If it seems to need some, that is a finding.
- The framework changes only when the editor cannot be built without the change. Each change is
  recorded here with the reason.
- Still no virtual DOM, state synchronization or SVG-specific API.

## Known before starting

Found by reading the code; the editor cannot be built without closing both.

| Gap | Smallest change |
| --- | --- |
| Events carry no pointer position | Add coordinates to `DomEvent` for pointer events |
| `SetAttribute("value", …)` does not change what a user has typed in | Add a command that sets the live value |

## Questions

| Question | How it is measured | What would change the design |
| --- | --- | --- |
| Can C# drive a drag, one message per pointer move? | Time from pointer move to the shape having moved, on each native host | Often more than one frame (16 ms): combine moves in the runtime, or let the page drag |
| Is re-rendering with `Html` enough for adding and removing shapes? | Time to re-render at 50, 200 and 1000 shapes; whether focus or selection is lost | It stutters or loses state at sizes a user would reach: add append and remove commands |
| Do plain commands keep canvas and panel in step? (Phase 9) | Count the places that update two views for one model change, and the stale-view bugs met | Repeated bugs of that kind: examine a synchronization layer |
| Are string selectors good enough? (Phase 8) | Count the selector and id mistakes met, and when each was noticed | Mistakes that surface late or silently: examine typed wrappers |
| Does batching need to come back? | Commands per user action; visible half-updated frames | Half-updated frames can be seen: revisit [batching](batching.md) |

## Result

The Photino host was removed on 2026-12-16, after these results were recorded.

Built 2026-12-16: `samples/Dendron.DiagramDemo`, about 320 lines of C# for the model, markup and
editor, plus a page and stylesheet. No JavaScript in the application.

### Verdict

The design carries this editor, with three additions. On Windows, updates made of several
commands could be seen half applied, so explicit batching was added. The weak points are that markup and updates are written twice, and that selector strings can be wrong
without saying so.

### Framework changes

| Change | Why it could not be avoided |
| --- | --- |
| `DomEvent.ClientX`, `ClientY` | A drag needs the pointer's position |
| `DomElement.Value` (command `value`, protocol 2) | The panel must replace what a user has typed |
| `ui.Batch()` (protocol 3) | Updates of several commands were half drawn |

### Strengths

- A drag driven from C# keeps up easily; no script in the page and no special API for it.
- Delegated events keep working after the shapes are re-rendered.
- `On` and `Off` were enough to listen for pointer moves only while dragging.
- SVG needs nothing of its own: markup from C# strings, then attributes.

### Weaknesses

- Each property of a shape is written in two places: in the markup (`Render.cs`) and in the
  targeted update (`Editor.cs`). Resizing repeats the ellipse geometry.
- Element ids such as `#shape3` and `#body3` are built by hand on both sides.
- `DomEvent` does not say what kind of element the target is. The Delete key has to be ignored
  in inputs, and the editor does that with `Checked is null`. That would not cover a
  `textarea` or `select`.
- There is no pointer capture and no button state, so a missed `pointerup` would leave the shape
  following the pointer until the next press. Not seen; not tried with a real mouse.
- Formatting numbers independently of the culture is left to the application.

### Answers

Timings are from `--measure`: macOS 26.6 arm64 (Release, three runs, both hosts) and Windows
with WebView2 (one run, 2026-12-16, a Debug build). Events are synthetic, so they cover
page → C# → page, not input hardware or painting. The page's clock counts whole milliseconds.

**Can C# drive a drag?** Yes.

| Pointer move to moved shape | macOS | Windows |
| --- | --- | --- |
| Median | 0–1 ms | 1–2 ms |
| 95th percentile | at most 2 ms | at most 7 ms |
| Worst single move | 21 ms | 24 ms |

This holds with 1000 shapes on the canvas, and moves sent every 8 ms did not queue up. No
combining of moves, and no dragging in the page, is needed.

**Is `Html` enough for adding and removing shapes?** Yes at the sizes a person draws.

| Add one shape to (median / worst) | macOS | Windows |
| --- | --- | --- |
| 50 | 5 / 7 ms | 7 / 9 ms |
| 200 | 11 / 15 ms | 15 / 18 ms |
| 1000 | 17 / 35 ms | 56 / 71 ms |

At 1000 shapes Windows takes three or four frames, which would be felt. Selection survives
because it is rendered from the model; the inputs are outside what gets replaced.

**Do plain commands keep canvas and panel in step?** Yes here. One model change updates two
views in four places (drag, selection, add, delete), and label, position, size and colour are
each written twice as above. No stale view turned up in the editor. One did in the timing code,
which changed the model without telling the editor; `Dom.Error` reported it as `noMatch`. No
case yet for a synchronization layer.

**Are string selectors good enough?** Mostly. No misspelled selector or id turned up. One
selector was wrong without any error: `body:not(:has(input:focus))`, meant to skip keys typed
into inputs, never matches `:focus` while the window is unfocused. Only the Photino self-test
showed it. Selectors that depend on page state are the risk, more than typos.

**Does batching need to come back?** Yes, because of Windows. Without it a move sent 3 commands
plus one per link, each its own script, and selecting sent about 12. Frames in which canvas, links and
panel disagreed, while dragging:

| Links on the dragged shape | WKWebView | Photino (macOS) | WebView2 |
| --- | --- | --- | --- |
| 1 | none | none | 15 of 196 (8%) |
| 20 | none | 4–7 of 174 | 23 of 197 (12%) |

The criterion above ("can be seen") is met in ordinary use on WebView2. Each instance lasts one
frame, and the check does not say whether the links or only the panel lagged.

With `ui.Batch()` around the editor's updates ([batching.md](batching.md)) there was no such
frame: three runs on macOS on either host, and one on Windows (0 of 189 with one link, 0 of 198
with 20). On Windows the median from a move to the moved shape, with moves every 8 ms, went
from 2 to 3 ms; the other timings did not change noticeably.

### Windows, Release with batching

A later run by `scripts/test-windows.ps1` (2026-12-16, commit 5be796a, without Photino;
[full output](../test-results/windows.txt), which later runs overwrite). The Windows columns
above are from the earlier Debug run without batching.

| | Earlier run | This run |
| --- | --- | --- |
| Drag, median (1 link) | 1 ms | 2 ms |
| Drag among 1000 shapes, 95th percentile | 7 ms | 16 ms |
| Add a shape to 50 (median) | 7 ms | 9 ms |
| Add a shape to 200 (median) | 15 ms | 21 ms |
| Add a shape to 1000 (median / worst) | 56 / 71 ms | 97 / 137 ms |

No frame was half updated. The timings are slower, at 1000 shapes markedly so: dragging there no
longer has room to spare within a 16 ms frame, and adding a shape takes about six frames. The
cause was not known at the time, and one run cannot separate batching, the build and other load on
the machine.

**The power state explains only part of it** (added 2026-12-16): after the next Windows runs, with
the laptop on its charger, 1000 shapes took a median of 33 to 40 ms, against 91 to 97 ms before.
A run on battery right after (commit `ae17dbb`) took 54 ms (p95 63 ms), so battery costs roughly a
third, not a factor of two or three. The earlier slow runs did not record the power state, so what
else differed (load, background activity, the build) is unknown. `scripts/test-windows.ps1` now
writes the power state at the top of `test-results/windows.txt`, so a slow run can be told apart.
The conclusions below do not depend on it.
This does not change the answers for drawings of a size a person makes.

### Not checked

A real mouse drag, the Delete key and the colour picker by hand; whether pressing the canvas
takes focus from an input.
