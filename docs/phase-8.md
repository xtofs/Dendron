# Phase 8: typed APIs

The question (PLAN.md, open design question 1): is the selector-based API enough, or would
typed wrappers, source generation or compile-time checks be worth their cost?

## Questions and criteria

Written before the investigation.

| Question | How it is measured |
| --- | --- |
| Which mistakes go unnoticed today? | Put realistic mistakes into the demos one at a time; record what the build, the framework and the self-tests say |
| What share of the string uses could a generator or analyzer check? | Count them in the three demos, by where the thing they name is defined |
| What does a typed approach cost? | Prototype what looks worth it; count lines, dependencies and changes to the framework |

An approach is worth adopting if it catches mistakes that today are silent or appear only at
run time, covers a good share of real uses, and lives beside selectors without changing
`IWebViewHost`.

## Result

Investigated 2026-12-16 on macOS. The code is in `experiments/typed-api`, outside the solution.

### Recommendation

**Keep the selector API, and add no typed wrappers to `Arbor.Core`.** A source generator for
the ids in `index.html` meets the criteria and is worth offering as a separate, optional
package. Build it only if compile-time checking of page ids is wanted: most of what it catches
is already reported at run time.

**Decision (project owner, 2026-12-16): no generator package for now.** The prototype stays in
`experiments/typed-api`.

For elements rendered from C#, share constants and id functions between the markup and the
updates. That is ordinary C# and needs nothing from Arbor.

### Which mistakes go unnoticed

`python3 experiments/typed-api/mistakes.py` puts one mistake at a time into a copy of the demos.

| Mistake | Build | `Dom.Error` | Self-test | Generator catches it |
| --- | --- | --- | --- | --- |
| Misspelled id in a command | passes | `noMatch` | fails | yes |
| Misspelled id in a handler registration | passes | **nothing** | fails | yes |
| Id renamed in `index.html` only | passes | `noMatch` | fails | yes |
| Misspelled class in `AddClass` | passes | **nothing** | **passes** | no |
| Misspelled class selector in a handler | passes | **nothing** | fails | no |
| Misspelled id of a rendered element | passes | `noMatch` | fails | no |
| Misspelled `data-*` key | passes | `handlerFailed` | fails | no |
| `data-*` renamed in the markup only | passes | `handlerFailed` | fails | no |
| Misspelled attribute name | passes | **nothing** | fails | no |
| Invalid selector | passes | `invalidSelector` | fails | yes, for ids |

The build catches none. The framework reports six of ten, only when that code runs, and without
a C# stack trace. Four are silent: nothing matches a handler, or the page accepts a name that
means nothing.

"Yes, for ids" and the other yeses assume the application uses the generated property instead
of writing the selector.

### What a generator or analyzer could check

The string uses in the three demos' application code:

| Use | Count | Defined in |
| --- | --- | --- |
| Id selector for an element in `index.html` | 49 (20 of them for handlers) | the page |
| Id selector for a rendered element | 15 | C# |
| Class or element selector | 7 | page, markup or built in |
| Attribute name | 12 | HTML and SVG |
| Class name | 9 | stylesheet and C# |
| `data-*` key | 2 | markup |

A generator reading the page reaches 49 of 94 (52%).

### Approaches

**Source generator** (prototyped). `ui.Page().Count` instead of `ui["#count"]`.

- 56 lines, one build-time package (`Microsoft.CodeAnalysis.CSharp`), no framework change.
- `TypedCounter` is the counter demo rewritten with it: 16 of its 17 selectors replaced (`body`
  stays), and the unchanged self-test passes.
- Renaming an id in the page fails the build at each use (`CS1061`).
- Needs pages in files. Only elements written in `index.html`.
- Before shipping: skip comments, report ids that map to the same name instead of dropping one,
  handle several pages, and add tests.

**Analyzer** checking selector literals against the page (not prototyped). The same coverage
with today's syntax. It has to find and interpret the literals, which is more work than
generating members.

**Constants and id functions in the application** (not prototyped). With `ShapeIds.Body(id)`
and `const string Selected = "selected"` used by both sides, a misspelling is a compile error.
It reaches rendered ids, class names and `data-*` keys, which the generator does not, but
nothing checks that the stylesheet agrees, and nothing stops a new literal.

**Report handler selectors that match nothing** (not prototyped). Would catch two of the silent
cases. It cannot run at `Ready`: the diagram editor listens on `.shape` while there are no
shapes. It could only be a check the developer asks for.

**Typed values and events** (not prototyped). Number overloads for `SetAttribute` would remove
the culture-independent formatting the diagram editor does by hand, and separate pointer and
keyboard events would remove nullable fields. Neither touches the mistakes above. No evidence
yet either way.

### Limits

- Ten mistakes chosen by hand, one of each kind; they say which kinds go unnoticed, not how
  often they happen. No misspelled selector turned up while building the editor.
- Three small applications by the framework's own author.
- The interpolated HTML handler in [TODO.md](../TODO.md) overlaps with rendered ids and was not
  investigated here.
