# Dendron

A small, command-oriented bridge between C# and the DOM of a desktop web view. Write the page in
HTML and CSS, drive it from C# with selectors, receive events with their data. One package
reference, no conditions: macOS (WKWebView) and Windows (WebView2).

```csharp
using Dendron;

class Program
{
    [STAThread]                                        // required on Windows
    static void Main()
    {
        var app = DendronWindow.Create("Hello", 500, 300, PageContent.FromEmbedded(typeof(Program).Assembly));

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

Put `index.html` and its files in a `ui` folder and embed them:

```xml
<EmbeddedResource Include="ui/**" LogicalName="ui/%(RecursiveDir)%(Filename)%(Extension)" WithCulture="false" />
```

The page is served as `dendron://app/index.html`, so stylesheets, scripts, modules and images
next to it load as on any web page.

- `ui["#id"].Text`, `.Html`, `.Value`, `.Hidden`, `.Enabled`, `SetHtml`, `AppendHtml`, `PrependHtml`, `AddClass`, `SetAttribute`,
  `GetAttributeAsync`; events `OnClick`, `OnInput`, `OnChange`, `OnKeyDown`, `OnKeyUp`, or
  `On("type", ...)`. An event carries the element's `data-*` attributes in `Data`.
- Markup is an interpolated string that escapes what you insert: `ui["#x"].SetHtml($"<b>{name}</b>")`.
  `Html($"...")` (`using static Dendron.HtmlRendering;`) makes it for a variable; `Html.Raw` marks trusted markup.
  Numbers in `SetAttribute($"...")` and `SetValue($"...")` are written the same in every culture.
- `using (ui.Batch()) { ... }` sends several changes in one step.
- `DENDRON_DEVTOOLS=1` lets you inspect the page (Inspect Element on macOS, F12 on Windows; PowerShell: `$env:DENDRON_DEVTOOLS = "1"`);
  `developerTools:` on `Create` overrides it.

Needs .NET 10. On Windows it needs the WebView2 Runtime, which Windows 11 includes. A publish
for one system contains only that system's host. There is no Linux host yet.

Version 0.1: the API may still change. Source and notes: https://github.com/xtofs/Dendron
