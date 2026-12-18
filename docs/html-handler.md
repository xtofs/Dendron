# Markup from interpolated strings

Investigated and adopted 2026-12-16, and **redesigned 2026-12-17** after the first package
(0.1.1) was used. The code is in `src/Dendron/Core` (`Html.cs`, `HtmlInterpolationHandler.cs`,
`InvariantInterpolationHandler.cs`, `HtmlRendering.cs`), the tests are in `tests/Dendron.Core.Tests`,
and the counter self-test checks the escaping in the real WebView. `experiments/html-handler` compares
the demos' markup with what they built from plain strings before.

## The design

Three things, kept apart so that each can have the name it should have:

| Type | Job |
| --- | --- |
| `Html` | finished markup that is safe to put into the page; immutable, made by `Html($"...")` or `Html.Raw(...)` |
| `HtmlInterpolationHandler` | what the compiler builds from `$"..."` where markup is expected; it escapes every value. Applications never write its name |
| `HtmlRendering` | static functions for `using static Dendron.HtmlRendering;`: `Html($"...")` makes markup, `Invariant($"...")` makes plain text |

Methods that take markup take the handler, so no function is needed there:
`ui["#x"].SetHtml($"<b>{name}</b>")`, `AppendHtml`, `PrependHtml`. Each also takes an `Html`
that was made elsewhere. A second handler, `InvariantInterpolationHandler`, serves the methods that take
plain text, `SetAttribute(name, $"...")`, `SetValue($"...")` and `SetText($"...")`: numbers and dates are
formatted independently of the culture, and nothing is escaped, because the text does not go through HTML.
For the compiler, `$"..."` prefers a handler parameter over a `string` one, so a plain `string` overload
beside it still takes variables and literals.

**Why it replaced "`Html` is its own handler".** The first design made the type the handler, which
gave `Html x = $"..."` for free. It also meant that the public type had `AppendLiteral` (which would add
unescaped text), that a conditional needed casts (`c ? (Html)$"a" : (Html)$"b"`), that a `Select`
needed `(Html)` on every item, and that attribute values, which are not markup, had no way to be
formatted without `FormattableString.Invariant`. A function named `Html` is easier to find and to read,
removes all of those, and the name of the type stays free of the compiler's needs.

## The promise

Every value is escaped so that it is safe **as element text or inside a quoted attribute**, and
numbers and dates are formatted independently of the culture. The handler does not look at where
a value lands. It promises nothing for `<script>`, `<style>`, `style="..."`, `href` and other
URLs, event attributes such as `onclick`, or unquoted attributes.

```csharp
using static Dendron.HtmlRendering;

var item = Html($"""<li title="{name}">{price:F2}</li>""");
var list = Html($"<ul>{Html.Each(people, p => $"<li>{p.Name}</li>")}</ul>");
var mixed = done ? Html($"<s>{text}</s>") : Html($"{text}");   // no casts
ui["#list"].Html = list;                                      // a property takes Html
ui["#note"].SetHtml($"<b>{name}</b>");                        // or a method takes the string
ui["#old"].SetHtml(Html.Raw(markup));                         // markup that is already safe
ui["#box"].SetAttribute("transform", $"translate({x} {y})");  // plain text, invariant
```

A nested `Html`, or a sequence of them, goes in as it is, so nothing is escaped twice.
`Html.Each(items, item => $"...")` makes the sequence from data, and `(item, i) => ...` also gets the
position. A text that is not markup, such as `Invariant($"M {a} {b}")`, goes into markup as a value
and is escaped there, which is right for an attribute.

## What the prototype showed

| Check | Result |
| --- | --- |
| Chess board, diagram shapes and links | identical to the demos' markup, also under a `de-DE` culture |
| Chess move list | the same once entities are decoded (`×` becomes `&#215;`) |
| Hostile text in element text, both kinds of quoted attribute, `textarea`, SVG text and attributes | read back unchanged in WKWebView; nothing got in |
| The same in an unquoted attribute | adds an attribute of its own, as expected |

Run the comparison with `dotnet run -c Release --project experiments/html-handler`, and add `-- --browser`
for the WebView check.

### Cost

Median of 300 runs, Release, Apple silicon.

| Markup | Plain strings | Handler |
| --- | --- | --- |
| Diagram, 50 shapes | 0.035 ms, 113 KB | 0.037 ms, 116 KB |
| Diagram, 1000 shapes | 0.47 ms, 1979 KB | 0.43 ms, 2186 KB |
| Chess board | 0.016 ms, 63 KB | 0.018 ms, 79 KB |

Up to a quarter more memory, and times within 0.05 ms. Putting 1000 shapes into the page takes
tens of milliseconds, so none of this would be noticed.

### What got simpler

- In the diagram's `Render.cs` the `FormattableString.Invariant` calls and the `HtmlEncode` call
  went, then the `Number` helper too: `SetValue($"{x}")` and `SetAttribute("width", $"{w}")`
  format numbers themselves, and `Transform` and `Path` return `Invariant($"...")`.
- Forgetting to encode is no longer possible in markup, and a plain string cannot reach the
  page by accident. These are all compile errors: a `string` variable, a literal without `$`, the
  result of `string.Concat`, or a `var` that holds an interpolated string, passed where markup is expected.

## Sharp edges

- **A `Select` whose items are strings** would print a type name. The handler throws when the markup
  is built. Make the items `Html` (`Html($"...")` in the lambda), or use `Html.Each`.
- Literal markup needs a `$`: `Html($"<hr>")`.
- `SetText`, `SetValue` and `SetAttribute` with an interpolated string write plain text, not markup.
- A format on a value that is not formattable is ignored, and alignment (`{x,5}`) does not
  compile.
- The name `Html` is both the type and the function. It works because the function is only ever
  called, and the type is only ever named; the unit tests cover `Html.Raw` and `Html($"...")` together.
