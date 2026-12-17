# An interpolated string handler for HTML

Investigated and **adopted 2026-12-16**. The type is `src/Dendron.Core/Html.cs`, its tests are in
`tests/Dendron.Core.Tests`, and the counter self-test checks the escaping in the real WebView.
`experiments/html-handler` compares the demos' markup with what they built from plain strings
before.

## Recommendation

**Adopt it, and make `DomElement.Html` take the handler's type.** It is about 70 lines with no
dependency, produced the same markup as both demos, escaped correctly in a real WebView and
costs nothing that matters. The second half is what makes it safe: while the property takes a
`string`, `ui["#x"].Html = $"<b>{name}</b>"` builds an unescaped string and looks protected.

## The promise

Every value is escaped so that it is safe **as element text or inside a quoted attribute**, and
numbers and dates are formatted independently of the culture. The handler does not look at where
a value lands. It promises nothing for `<script>`, `<style>`, `style="..."`, `href` and other
URLs, event attributes such as `onclick`, or unquoted attributes.

```csharp
Html item = $"""<li title="{name}">{price:F2}</li>""";
Html list = $"<ul>{people.Select(p => (Html)$"<li>{p.Name}</li>")}</ul>";
ui["#list"].Html = list;                 // only Html fits
ui["#old"].Html = Html.Raw(markup);      // markup that is already safe
```

A nested `Html`, or a collection of them, goes in as it is, so nothing is escaped twice.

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

### What gets simpler, and what does not

- In the diagram's `Render.cs`, four `FormattableString.Invariant` calls and the
  `HtmlEncode` call go.
- **Three culture-independent calls remain.** `Transform`, `Path` and `Number` make plain
  strings for `SetAttribute` and `Value`. A handler for markup does not reach them; number
  overloads there would.
- Forgetting to encode is no longer possible in markup, and a plain string cannot reach the
  page by accident. These are all compile errors: assigning a `string` variable, a literal
  without `$`, the result of `string.Concat`, or a `var` that holds an interpolated string.

## Sharp edges

- **A conditional needs casts.** `c ? $"a" : $"b"` is a `string`. A `switch` expression works
  without them.
- **A `Select` without its `(Html)` cast** yields strings. Left alone it would print a type name,
  so the prototype throws when the markup is built.
- Literal markup needs a `$`: `$"<hr>"`.
- The compiler needs public `Append` methods. They are hidden from completion, but
  `AppendLiteral` would add unescaped text if someone called it.
- A format on a value that is not formattable is ignored, and alignment (`{x,5}`) does not
  compile.
- **Moving old code: remove `WebUtility.HtmlEncode`.** Left in place it still compiles, and the
  value is encoded twice, so `<` shows as `&lt;`.

## Left out

- **Re-indenting multi-line values.** Raw string literals trim their own indentation. Indenting
  a value would change what a `textarea` or `pre` shows, for output only read in the developer
  tools.
- **Detecting unsafe places.** That is an analyzer's job, if it proves worthwhile.

## What adopting changed

- `DomElement.Html` changed from `string` to `Html`. This breaks existing code, which is cheapest
  before 1.0.
- The chess and diagram markup is `Html`, and the counter demo no longer encodes by hand.
- The protocol and the hosts did not change.

## Limits

Timings are from one machine, and the markup was written by the framework's author. The
escaping checks also pass on WebView2: the counter and chess self-tests of the Windows run of
10c29ac (see `test-results/windows.txt`) read hostile values back unchanged. The costs were not
measured there.
