# Phase 7: validation with a diagram editor

Chosen 2026-12-16. Chess already covers clicks, targeted updates, re-rendering with `Html` and
SVG. A diagram editor with a property panel covers what chess never touches: continuous pointer
input, shapes that come and go, and forms kept in step with a model.

## The application

`samples/Arbor.DiagramDemo`, an SVG canvas beside a property panel:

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

To be written when the editor is done: strengths, weaknesses, and an answer to each question,
including "the current design is enough".
