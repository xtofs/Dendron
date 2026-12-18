# Dendron

Write the page in HTML and CSS, drive it from C#. Dendron is a small bridge between C# and the DOM of a
desktop web view: select elements with CSS selectors, change them with plain properties, receive
events with their data. No JavaScript for routine UI work, no virtual DOM, no state to
keep in sync. macOS (WKWebView) and Windows (WebView2) from one package reference.

```csharp
using Dendron;

class Program
{
    [STAThread]                                        // Windows requires it; top-level statements cannot carry it
    static void Main()
    {
        var app = DendronWindow.Create("Hello", 500, 300, """<button id="go">Go</button><div id="status"></div>""");

        var clicks = 0;                                // the state lives in C#
        app.Ui["#go"].OnClick += _ =>
        {
            clicks++;
            app.Ui["#status"].Text = $"Clicks: {clicks}";   // and is shown by writing it to the page
        };

        app.Run();
    }
}
```

## Install

```bash
dotnet add package Dendron
```

Needs the .NET 10 SDK. A console project's `Program.cs` needs an explicit `[STAThread] static void Main` on
Windows (the example above); top-level statements run on the wrong kind of thread there. On Windows it needs the WebView2 Runtime, which Windows 11 includes. A
publish for one system (`dotnet publish -r osx-arm64`, `-r win-x64`) contains only that system's
host. There is no Linux host yet. This is version 0.1, so the API may still change.

## Pages in files

Put `index.html`, stylesheets, scripts and images in a `ui` folder and embed them:

```xml
<EmbeddedResource Include="ui/**" LogicalName="ui/%(RecursiveDir)%(Filename)%(Extension)" WithCulture="false" />
```

```csharp
var app = DendronWindow.Create("Hello", 500, 300, PageContent.FromEmbedded(typeof(Program).Assembly));
```

The window answers the page's requests itself, from memory, as `dendron://app/index.html`. Nothing
is written to disk, and relative links (`app.css`, `pieces.svg#white-king`, `fetch("data.json")`)
work the same on macOS and Windows, because they share one origin. Keep `<meta charset="utf-8">`
in the page. A page that fits in a string can still be passed as one.

`PageContent.FromFolder("ui")` reads the files from disk each time the page asks for them, instead
of from the assembly. That lets you edit the HTML or CSS and start the already built program
again without rebuilding. There is no call to reload a running window yet ([TODO.md](TODO.md)).

## Organising an application

Three parts, each doing one job:

- **The page** (`ui/index.html`, CSS) is the structure and the look. Give every element you will
  touch an `id`, and write what never changes as plain HTML.
- **C# fields** hold the state: a count, a list, the selected item. The page keeps no state of
  its own that you need, and cannot be read back, so the truth lives in C#.
- **Handlers and render functions** connect them. A handler changes the state, then calls the
  function that shows it.

```csharp
var items = new List<string>();
var draft = "";

void Render()                                   // one function per part of the page
{
    ui["#list"].Html = Html.Each(items, (item, i) =>
        $"""<li>{item} <button class="remove" data-index="{i}">x</button></li>""");
    ui["#count"].Text = $"{items.Count} open";
}

ui["#new"].OnInput += e => draft = e.Value ?? "";   // text boxes are write-only: remember what was typed

ui["#add"].OnClick += _ =>                          // handler: change the state, then Render
{
    if (draft == "") return;
    items.Add(draft);
    draft = "";
    ui["#new"].Value = "";
    Render();
};

ui["#list .remove"].OnClick += e =>                 // buttons made by Render(): found by selector,
{                                                   // told apart by their data-* attribute
    items.RemoveAt(int.Parse(e.Data["index"]));
    Render();
};

ui.Ready += Render;                                 // draw the first state once the page is loaded
```

**Which call to use**

| You want to | Use |
| --- | --- |
| show a number or a sentence | `Text = ...` (shown literally, `<` included) |
| show a part of the page that depends on the state | `SetHtml($"...")` or `Html = ...` from a render function that draws it all |
| add to something that only grows (a log, a chat) | `AppendHtml` or `PrependHtml`: what is there stays |
| change one thing about an existing element | `Value`, `Hidden`, `Enabled`, `AddClass`, `ToggleClass`, `SetAttribute` |
| change several things at once | `using (ui.Batch()) { ... }`, so no frame shows only some of them |

**Rules that make it work**

- **Redraw a part from the state.** Do not edit the page piece by piece to match a change;
  write `Render()` once and call it after every change. It is cheap for small pages, and
  `Batch` or `AppendHtml` cover the larger ones. If one render function grows long, split it
  by region (`RenderList`, `RenderSidebar`) and call the ones that changed.
- **Handlers outlive the elements.** `ui["#list .remove"].OnClick` is registered once, by
  selector, and keeps working after `Render()` replaces the buttons. Say which item was meant with
  a `data-*` attribute and read it from `e.Data`; do not register a handler per item.
- **Values you interpolate are escaped.** `$"<li>{item}</li>"` is safe for any `item`.
  `Html.Raw(...)` is not, so use it only for markup you wrote.
- **Draw a list with `Html.Each(items, item => $"<li>{item}</li>")`.** The lambda is an interpolated
  string, so what you insert is escaped; a second parameter gives the position, `(item, i) => ...`.
  If you need your own `Select`, wrap each piece in `Html($"...")` (`using static Dendron.HtmlRendering;`).
  Do not `string.Join` pieces of markup yourself: that makes a plain string, which is escaped, and the
  page shows the tags as text.
- **Draw the first state in `ui.Ready`.** Commands sent earlier are held until the page is
  ready, but nothing you read back (`GetAttributeAsync`) works before it.
- **A selector means its first match.** To address one of many, give it an id, or a `data-*`
  attribute and a selector such as `ui["[data-id='7']"]`.

## Styling what you create

The page is one ordinary document, so a stylesheet written for the page styles the markup you
add later just the same. Write the CSS in `ui/app.css`, link it from `index.html`, and have
C# only choose **which class** an element has. You do not set colours or sizes from C#.

```css
#list li            { padding: .4rem; border-bottom: 1px solid #ddd; }
#list li.done       { text-decoration: line-through; color: #888; }
#list li[data-late] { color: crimson; }
body.dark           { background: #1e1f22; color: #eee; }
```

```csharp
ui["#list"].Html = Html.Each(items, item =>
    $"""<li class="{(item.Done ? "done" : "")}" {(item.Late ? "data-late" : "")}>{item.Text}</li>""");

ui["body"].ToggleClass("dark");                 // a state of the whole page: one class on body
```

- **Put state in the markup, in the render function.** `class="{(item.Done ? "done" : "")}"`
  keeps the look tied to the data. A class added later with `AddClass` to an element that
  `Render()` then replaces is gone, so use `AddClass`, `ToggleClass` and `SetAttribute` on
  elements that stay (`body`, a panel, a button), and the markup for generated ones.
- **Classes and `data-*` attributes, not inline styles.** Both are selectable in CSS
  (`.done`, `[data-late]`), and a theme is a change in the stylesheet, not in C#. There is no
  call yet for setting a style from C# ([TODO.md](TODO.md)). Numbers can go into a quoted
  `style="left: {x}px"` safely, but text should not go into `style`, `<style>` or unquoted
  attributes.
- **Custom properties give one place for the theme.** `body { --accent: #3b82f6 }`,
  `button { background: var(--accent) }`, and `body.dark { --accent: #93c5fd }` change every
  button with one class.
- **SVG works the same way.** Elements you add with `Html` inside an `<svg>` are styled by the
  stylesheet (`.shape.selected { stroke: blue }`), as the chess and diagram samples do.
- **No stylesheet file?** Pages passed as a string can carry a `<style>` block in the string.
  That is fine for a first try; move it to a file when it grows.

## The calls

- `ui["selector"]` acts on the **first** match of a CSS selector.
- `Text`, `Html`, `Value`, `Hidden`, `Enabled` are write-only. `GetAttributeAsync` reads an attribute
  (only after `Ready`).
- `OnClick`, `OnInput`, `OnChange`, `OnKeyDown`, `OnKeyUp`, or `On(type, handler)`. An event carries the
  element's `data-*` attributes in `Data`. For async handlers use `On(type, async e => ...)`, not `+=`
  (which would be `async void`).
- Render the initial UI in `ui.Ready`. Commands issued earlier are held until then.
- `using (ui.Batch()) { ... }` sends several commands together, so that no frame shows only some
  of them.
- **Markup** is written as an interpolated string and every value in it is escaped:
  `ui["#x"].SetHtml($"<b>{name}</b>")`. They are safe as element text and in quoted attributes, not in
  `<script>`, `<style>`, URLs, event attributes or unquoted attributes. Nothing is sanitized:
  `Html.Raw(markup)` goes in as it is. To make markup in a variable or a return value, bring in
  `using static Dendron.HtmlRendering;` and write `Html($"<b>{name}</b>")` ([details](docs/html-handler.md)).
- `Text` shows its string literally, `<` included. To put in markup, use `SetHtml`.
- To grow a list, `AppendHtml` and `PrependHtml` add to the element without touching what is there:
  `ui["#list"].AppendHtml($"<li>{text}</li>");`
- To draw a whole list from data: `ui["#list"].SetHtml(Html.Each(items, i => $"<li>{i}</li>"));`
- **Numbers in attributes and values** need no formatting by hand: `ui["#box"].SetAttribute("transform",
  $"translate({x} {y})")`, `ui["#x"].SetValue($"{x}")` and `SetText($"{n} open")` write them the same way in
  every culture. A helper that returns such text, for use in either, is `Invariant($"translate({x} {y})")`.
- Subscribe to `ui.Error` to see failed commands and handler exceptions (default: stderr).

Not there yet, and known: links and forms that navigate the window away, `window.open`, `confirm` and
`prompt` dialogs on macOS, reading properties, focus, styles ([TODO.md](TODO.md)). What works in the
web view, such as `<dialog>`, modules, `fetch`, `localStorage` and modern CSS, is in
[docs/web-practices.md](docs/web-practices.md).

## Developer tools

The page can be inspected when the environment variable `DENDRON_DEVTOOLS` is `1` or `true`: right-click
the page and choose Inspect (F12 on Windows, not yet tried).

```bash
DENDRON_DEVTOOLS=1 dotnet run
```

In PowerShell the variable is set first: `$env:DENDRON_DEVTOOLS = "1"; dotnet run`.

The `developerTools` argument of `DendronWindow.Create` changes that: `DeveloperTools.Never` ignores
the variable, `DeveloperTools.Always` turns the tools on. Reload, from the tools or a menu, loses
everything C# rendered into the page.

```csharp
var app = DendronWindow.Create("Hello", 500, 300, page, developerTools: DeveloperTools.Never);
```

## Window size and position

A window opens where it was closed last, and the width and height passed to `Create` are only the
first-run default. It is kept in one line of text, `window.txt`, in the application's local data
folder (`~/Library/Application Support/<app>` on macOS, `%LOCALAPPDATA%\<app>` on Windows).
A missing or unreadable file, or a position on no monitor, falls back to the default. Pass
`rememberBounds: false` to turn it off.

## Samples

A counter with a theme toggle, an SVG chessboard and a diagram editor, in [samples](samples), each
with its HTML and CSS in a `ui` folder. They need the .NET 10 SDK:

```bash
dotnet run --project samples/Dendron.CounterDemo
```

## Learn more

[Architecture](docs/architecture.md), [bridge protocol](docs/protocol.md), [error handling](docs/error-handling.md),
[design tradeoffs](docs/design-tradeoffs.md) and [lessons learned](docs/lessons-learned.md) explain why it
is built this way. To work on Dendron itself, see [docs/development.md](docs/development.md); the plan is in
[PLAN.md](PLAN.md) and open items in [TODO.md](TODO.md). Licence: MIT.
