# Dendron Project Plan

## Executive Summary

Dendron is a lightweight C# ↔ DOM framework for desktop applications that use a WebView for rendering HTML, CSS, and SVG.

The framework aims to provide the convenience that jQuery historically provided for browser applications, but from C#. Instead of exposing only a low-level message bridge between C# and JavaScript, Dendron should expose a simple DOM manipulation API that allows applications to set text, replace HTML, manipulate attributes, modify CSS classes, and handle browser events directly from C#.

Example:

```csharp
ui["#status"].Text = "Connected";

ui["#saveButton"].AddClass("disabled");

ui["#board"].Html = RenderBoard(game);

ui["#piece42"]
    .SetAttribute("transform", transform);
```

Dendron is intentionally command-oriented rather than state-oriented.

Current experience from Photino prototypes suggests that explicit update methods are easy to understand and sufficiently powerful:

```csharp
UpdateBoard();

UpdateSidebar();

UpdateStatus();
```

Each update method regenerates the necessary HTML or SVG and replaces the affected DOM region. This approach avoids the complexity of virtual DOMs, diffing systems, reactive state propagation, and component frameworks while remaining practical for real applications.

The first version should optimize for:

- HTML, CSS, and SVG as the UI technology.
- C# as the primary application language.
- A small and understandable implementation.
- Cross-platform operation on Windows and macOS.
- Minimal framework concepts.
- Direct DOM manipulation.
- Event handling from C#.
- Full support for replacing HTML and SVG fragments.

Open questions such as source-generated typed APIs, batching strategies, host implementations, and higher-level state synchronization should be informed by experience from the prototype rather than assumptions made in advance.

The primary objective of the prototype is to determine how far a simple command-based model can scale before more advanced abstractions become necessary.

---

# Vision

Dendron should provide a modern desktop application development model based on:

- C# for application logic.
- HTML for structure.
- CSS for styling.
- SVG for rich graphics.
- Platform-native WebViews for rendering.

Applications should not need:

- XAML.
- Component frameworks.
- Virtual DOMs.
- Reactive state systems.
- Large frontend toolchains.
- Significant JavaScript code.

Dendron should make WebView applications feel natural to .NET developers.

---

# Guiding Principles

## Favor Explicitness

Prefer:

```csharp
UpdateBoard();
```

over:

```csharp
StateHasChanged();
```

The code responsible for state changes should also be responsible for updating the UI.

---

## Favor Simplicity

Add abstractions only when practical experience demonstrates a need.

Do not adopt patterns solely because other UI frameworks use them.

---

## HTML Is a Feature

The framework should embrace:

```csharp
ui["#content"].Html = RenderView(model);
```

Replacing a DOM subtree with newly rendered HTML or SVG is a valid and encouraged technique.

---

## SVG Is First-Class

SVG should not require a separate rendering system.

SVG is simply DOM.

Existing APIs should work seamlessly for:

- diagrams
- games
- editors
- dashboards
- visualizations

---

## Command API First

The command API is the foundation.

Any future state binding or synchronization systems must be layered on top of the command API rather than replacing it.

---

# Non-Goals

The framework is not:

- A replacement for Blazor.
- A React-like framework.
- A virtual DOM implementation.
- A component framework.
- A frontend build system.
- An SPA framework.
- An MVVM framework.
- A reactive state management framework.

The browser DOM remains the rendering model.

---

# High-Level Architecture

```text
Application
    │
    ▼
Dendron API
    │
    ▼
Command Queue
    │
    ▼
Bridge Protocol
    │
    ▼
Host Abstraction
    │
    ▼
Platform WebView
    │
    ▼
Browser DOM
```

Applications interact only with Dendron APIs.

The framework translates those API calls into operations executed against the browser DOM.

---

# Core Concepts

## IWebViewHost

Dendron depends on a minimal hosting abstraction.

Initial candidate:

```csharp
public interface IWebViewHost
{
    Task ExecuteScriptAsync(string script);

    Task<T?> EvaluateScriptAsync<T>(string script);

    event EventHandler<MessageReceivedEventArgs>
        MessageReceived;
}
```

Additional APIs should be introduced only when required.

The host abstraction should remain as small as possible.

---

## IDom

Primary application entry point.

```csharp
public interface IDom
{
    DomElement this[string selector] { get; }

    DomElement Query(string selector);
}
```

Example:

```csharp
ui["#counter"].Text = "42";

ui.Query(".player").AddClass("active");
```

---

## DomElement

Represents a DOM selector.

Initial API:

```csharp
public sealed class DomElement
{
    public string? Text { set; }

    public Html? Html { set; }

    public bool Hidden { set; }

    public bool Enabled { set; }

    public void AddClass(string name);

    public void RemoveClass(string name);

    public void ToggleClass(string name);

    public void SetAttribute(
        string name,
        string value);

    public Task<string?>
        GetAttributeAsync(string name);
}
```

Properties are write-only. A synchronous getter would have to block on the WebView, which can deadlock the UI thread. Reads are asynchronous, as with `GetAttributeAsync`.

The initial implementation may assume selectors resolve to a single element.

Collection APIs may be added later.

---

# HTML Support

Applications must be able to replace arbitrary HTML.

Example:

```csharp
ui["#content"].Html =
    RenderPage(model);
```

Equivalent browser operation:

```javascript
element.innerHTML = html;
```

The framework should not sanitize HTML.

Since 2026-12-16 `Html` is a type that an interpolated string builds, escaping the values put into
it ([docs/html-handler.md](docs/html-handler.md)). That is escaping, not sanitizing: the markup
itself is still the application's responsibility.

Applications remain responsible for content safety.

---

# SVG Support

SVG is a primary scenario.

Examples:

```csharp
ui["#board"].Html = svgMarkup;
```

```csharp
ui["#piece"]
    .SetAttribute(
        "transform",
        transform);
```

```csharp
ui["#piece"]
    .AddClass("selected");
```

No SVG-specific APIs should be required.

The existing DOM abstraction should be sufficient.

---

# Events

Dendron must support browser events.

Example:

```csharp
ui["#saveButton"].OnClick += HandleSave;
```

Alternative:

```csharp
ui["#saveButton"]
    .On("click", HandleSave);
```

Initial event support:

- click
- input
- change
- keydown
- keyup

Events originate in the browser and are forwarded to C#.

---

# Lightweight JavaScript Runtime

A small JavaScript runtime should be injected automatically.

Responsibilities:

- selector resolution
- command execution
- event registration
- event forwarding
- batching support

The implementation should remain small and understandable.

Prefer hundreds of lines over thousands.

---

# Bridge Protocol

The protocol is an internal implementation detail but should remain explicit and inspectable.

Example command:

```json
{
  "op": "text",
  "selector": "#status",
  "value": "Connected"
}
```

Example command batch:

```json
[
  {
    "op": "text",
    "selector": "#a",
    "value": "A"
  },
  {
    "op": "text",
    "selector": "#b",
    "value": "B"
  }
]
```

The protocol should remain simple enough to debug manually.

---

# Open Design Question 1

## Strongly Typed API vs jQuery-like API

Should the public API prioritize:

```csharp
ui["#saveButton"].AddClass("disabled");
```

or

```csharp
ui.Id("saveButton").Disabled = true;
```

or

```csharp
ui.SaveButton.Disabled = true;
```

Questions:

- How much compile-time safety is desirable?
- Is a selector-based API already sufficient?
- Would source generation provide value?
- Can generated wrappers coexist with selector-based APIs?

Initial implementation should remain selector-based.

**Investigated in Phase 8:** see [docs/phase-8.md](docs/phase-8.md).

### The problem

The compiler sees a selector, an attribute name or a `data-*` key as ordinary text. What can go
wrong, with the diagram editor ([findings](docs/phase-7.md)) as the example:

| Weak spot | In the editor | When it shows |
| --- | --- | --- |
| Selector or id misspelled, or renamed on one side only | ids such as `#shape3` are built by hand in both the markup and the updates | At run time, as `noMatch` through `Dom.Error`, without a C# stack trace. A handler for a selector that matches nothing is silent |
| Selector valid but not meaning what was intended | `body:not(:has(input:focus))` never matched in an unfocused window | Silently, as wrong behaviour |
| Values are strings | `int.Parse(e.Data["shape"])`; numbers formatted by hand, independently of the culture | At run time, or silently as a broken attribute |
| Every event has every field | `ClientX`, `Key` and `Value` are all nullable; the kind of target is unknown | Silently |

No misspelled selector turned up while building the editor. The investigation has to establish
how large the problem is, not only how to solve it.

### Potential solutions

They can be combined, and each must coexist with selectors.

| Approach | Would catch | Would not catch | Cost |
| --- | --- | --- | --- |
| Conventions in the application: one method per id, constants for class names | One-sided renames in code | Mismatches with the HTML file | None to the framework |
| Typed values: `SetAttribute` overloads for numbers, typed reading of `Data`, separate pointer and keyboard events | Formatting and parsing errors, reading a field the event does not have | Wrong selectors | Small, but widens the API |
| Source generator reading `ui/index.html`, giving `ui.SaveButton` | Misspelled or removed ids, at compile time | Elements rendered from C#, such as `#shape3` | A generator to build and maintain; needs pages in files |
| Analyzer checking selector literals against the page | The same, keeping today's syntax | Selectors built at run time | Similar; only warns |
| Typed handle for rendered elements, one object giving both the id in the markup and the selector | Markup and updates drifting apart | Anything written only in HTML or CSS | Small; relates to the [HTML handler](docs/html-handler.md) |
| Development-time check: report selectors that match nothing | Typos, including in handlers | Elements that appear later | Runtime only; no new API |

None of these would have caught the `:focus` selector above.

---

# Open Design Question 2

## Batching and Async Model

Every DOM operation potentially crosses a process boundary.

Naive implementation:

```csharp
ui["#a"].Text = "A";

ui["#b"].Text = "B";

ui["#c"].Text = "C";
```

Potential batching:

```csharp
using (ui.Batch())
{
    ui["#a"].Text = "A";

    ui["#b"].Text = "B";

    ui["#c"].Text = "C";
}
```

Questions:

- Should batching be explicit or automatic?
- Should updates flush every frame?
- Should property setters queue work?
- Should APIs be asynchronous?
- How should failures be reported?

The implementation phase should include a design proposal before finalizing the API.

---

# Open Design Question 3

## Command API vs State Synchronization

The current prototype direction assumes a command-oriented model.

Example:

```csharp
ui["#status"].Text = status;

ui["#board"].Html =
    RenderBoard(boardState);

ui["#details"].Html =
    RenderDetails(selection);
```

The application owns all state.

When state changes, the application explicitly updates DOM regions.

Typical structure:

```csharp
UpdateBoard();

UpdateSidebar();

UpdateStatus();
```

Current observations from Photino experiments:

- The C# code already knows which state drives which UI region.
- Rendering functions are easy to understand.
- Update methods are easy to locate and debug.
- No virtual DOM is required.
- No diffing algorithm is required.
- HTML and SVG generation remain ordinary C# code.
- The mental model remains imperative and explicit.

Example:

```csharp
void UpdateBoard()
{
    ui["#board"].Html =
        RenderBoard(game);
}
```

Future possibilities may include:

```csharp
ui.Bind(
    "#status",
    vm => vm.Status);
```

or:

```csharp
ui.Update(viewModel);
```

Questions:

- Is explicit DOM manipulation sufficient as applications grow?
- At what scale would synchronization become beneficial?
- Can synchronization be layered on top of commands?
- Should commands remain the fundamental primitive?

The prototype should be built around the command API.

The purpose of the prototype is to gather evidence.

State synchronization should not be implemented until experience demonstrates a need.

---

# Demo Application Requirements

A demo application is required throughout development.

## Counter Demo

Demonstrates:

- text updates
- button events
- bidirectional communication

Example:

```csharp
count++;

ui["#count"].Text =
    count.ToString();
```

---

## Theme Toggle Demo

Demonstrates:

```csharp
ui["body"]
    .ToggleClass("dark");
```

Focus:

- CSS class management
- simple UI state updates

---

## SVG Board Demo

Create a chessboard using SVG.

Requirements:

- SVG generated from C#
- Click handling through Dendron
- Piece movement through DOM updates
- Selection highlighting with CSS classes

No canvas.

Pure SVG.

Demonstrates:

- SVG rendering
- event handling
- attribute updates
- larger-scale UI updates

---

# Phased Roadmap

## Phase 0 - Architecture Spike

### Goal

Validate the basic architecture.

### Deliverables

- Repository setup.
- Solution structure.
- Photino-based prototype host.
- C# → JavaScript communication.
- JavaScript → C# communication.

Example:

```csharp
await host.ExecuteScriptAsync(
    "document.body.innerHTML='Hello';");
```

### Success Criteria

- C# can call JavaScript.
- JavaScript can call C#.
- Works on Windows and macOS.

Photino is a prototype vehicle only.

It is not yet considered a long-term dependency.

---

## Phase 0.5 - Host Abstraction Investigation

### Goal

Determine whether Dendron can completely decouple itself from Photino.

### Questions

- What is the smallest useful host abstraction?
- Does Dendron need functionality beyond:
  - script execution
  - script evaluation
  - message passing
- Can native platform WebViews satisfy Dendron directly?

### Candidate Future Hosts

Windows:

```text
WebView2
```

macOS:

```text
WKWebView
```

### Deliverable

Document a stable `IWebViewHost` abstraction.

### Success Criteria

If the abstraction is sufficiently small, Dendron should target native platform WebViews directly.

Photino should then be treated as an optional implementation rather than a core dependency.

---

## Phase 1 - Minimal Command Framework

### Goal

Build the smallest useful Dendron implementation.

### Scope

Support:

- Text updates
- HTML updates
- CSS class manipulation

No events.

No batching.

### Success Criteria

Build simple applications with no application-side JavaScript.

---

## Phase 2 - Events

### Goal

Support practical interaction.

### Scope

Add:

- click
- input
- change
- keydown
- keyup

### Success Criteria

Interactive applications work entirely through Dendron APIs.

---

## Phase 3 - SVG First-Class Support

### Goal

Validate SVG as a primary rendering technology.

### Success Criteria

Implement the SVG chessboard demo.

No SVG-specific Dendron APIs should be required.

---

## Phase 4 - Protocol Stabilization

### Goal

Review lessons from previous phases.

### Deliverables

- protocol specification
- error handling strategy
- serialization strategy

### Success Criteria

Stable protocol suitable for long-term use.

---

## Phase 5 - Batching Prototype

### Goal

Determine whether batching provides meaningful value.

### Questions

- explicit batching
- automatic batching
- frame-based flushing
- performance gains

### Success Criteria

Use measurement rather than assumptions.

---

## Phase 6 - Native Hosts

### Goal

Implement platform-native hosts.

Potential packages:

```text
Dendron.WebView2
Dendron.WkWebView
```

Optional:

```text
Arbor.Photino
```

### Success Criteria

Dendron.Core operates independently of Photino.

Photino becomes optional.

---

## Phase 7 - Real Application Validation

### Goal

Validate Dendron with a non-trivial application.

### Candidate Applications

- chess GUI
- Amazons GUI
- diagram editor
- SVG editor
- finance UI
- property editor

### Success Criteria

Document strengths and weaknesses discovered through actual usage.

This is the most important phase.

Most future design decisions should be based on the outcome.

---

## Phase 8 - Evaluate Typed APIs

### Goal

Determine whether selector-based APIs remain sufficient. The problem and candidate solutions are
described under Open Design Question 1.

### Investigate

- source generators
- typed wrappers
- compile-time validation

### Success Criteria

Evidence-based recommendation.

---

## Phase 9 - Evaluate State Synchronization

### Goal

Answer Open Design Question 3.

Current assumption:

```csharp
UpdateBoard();

UpdateSidebar();

UpdateStatus();
```

remains sufficient.

### Success Criteria

Either:

- command APIs remain primary

or

- a higher-level synchronization layer is justified

Commands remain the foundation in either case.

---

## Phase 9.5 - Packaging for Other Developers

Added 2026-12-16. Numbered between 9 and 10 so that the existing phase numbers stay valid.

### Goal

An application written by someone else adds **one** NuGet package, writes no `.csproj`
conditions, and gets the host for the operating system it runs on.

```xml
<PackageReference Include="Dendron.Something" Version="..." />
```

```csharp
var app = DendronWindow.Create("Hello", 500, 300, page);   // macOS, Windows, later Linux
```

Today the samples reference both hosts and choose in `samples/Shared/SampleWindow.cs`. That does
not scale to three hosts and is not something to hand to other developers.

### Design to try

How .NET itself does it, rather than MAUI's way: MAUI multi-targets platform frameworks and needs
workloads, which Dendron's plain P/Invoke hosts do not.

- One package with a **reference assembly** in `ref/net10.0`: the public API only (`Dom`,
  `DomElement`, `Html`, `DendronWindow`, ...). The application compiles against it.
- Per-OS **implementations** with the same assembly identity under
  `runtimes/win/lib/net10.0`, `runtimes/osx/lib/net10.0` and later `runtimes/linux/lib/net10.0`.
  The one for the runtime identifier is chosen when the application runs or is published.
- `DendronWindow.Create(...)` is the only place that knows about hosts, so nothing else changes.

Two ways to produce the implementations, which the spike decides between:

| | One assembly built three times | Core plus host assemblies |
| --- | --- | --- |
| How | `Dendron.dll` with a host compiled in per OS, selected by a build property | `Dendron.Core` for everyone, and `Dendron.WkWebView` and the others loaded by name |
| For | one identity, no loading by name, trimming and AOT friendly | hosts stay separate projects as they are |
| Against | three builds of one project, the Windows build alone references WebView2 | reflection, and trimming has to be told |

### Open questions

- Does a plain `dotnet build` with no runtime identifier copy every OS's implementation into
  `bin/runtimes/`? Probably, and harmless, but the README should say so. `dotnet publish -r <rid>`
  should leave only one.
- Does the reference assembly keep IntelliSense and `IsPackable` simple? Is a hand-built `ref/`
  folder needed?
- Does a package restored from a local folder behave like one from nuget.org for all of the above?
- **The name.** Decided 2026-12-16: **Dendron** (the project was called Arbor until then). `Arbor`
  on nuget.org is a tree-listing command line tool, so it could not have been the package id.
  `Dendron`, `Dendron.Core`, `Dendron.Desktop`, `Dendron.UI` and `Dendron.WebView` did not exist on
  nuget.org when checked. A note-taking tool of the same name (`dendronhq/dendron`) is on GitHub,
  in an unrelated field. Still open: the exact package id, and whether the `Dendron.` prefix can
  be reserved. The spike can use `Dendron` itself as the placeholder.

### Steps

1. **Spike.** *(2026-12-17: done on macOS and Windows, layout A chosen; see [docs/packaging-spike.md](docs/packaging-spike.md).)* Build a local `.nupkg` with the reference assembly and the macOS and Windows
   implementations. Reference it from a sample outside the solution, as an outside developer would,
   and run it on the Mac and on Windows (`scripts/test-windows.ps1` can build such a sample).
   Record what a plain build and a publish contain. Decide between the two layouts above.
2. **Linux host.** `Dendron.WebKitGtk` as in [docs/linux-investigation.md](docs/linux-investigation.md),
   tested in a container, then added to the package as a third implementation.
3. **Make it the way the samples work.** *(2026-12-17: done on macOS; Windows run pending. `src/Dendron` is the one project, `packaging/` and `scripts/pack.ps1` build the package, `tests/Packaging` uses it. The samples reference the project, not the package, and `DendronWindow.Create` is the only host switch; see [docs/packaging-spike.md](docs/packaging-spike.md).)* The samples reference the package layout and use
   `DendronWindow.Create`; `SampleWindow` keeps only the option checks.
4. **Name and publish.** Choose the id, reserve it, add versioning and package metadata, and
   write the README section for people who use Dendron.
5. **Check it from outside**, on every supported OS, from the published package.

### Success Criteria

- A new application needs one package reference and no conditions.
- The samples build and pass their self-tests on all three systems through the package.
- A published application contains one host.
- Nothing in `Dendron.Core`'s public API mentions an operating system.

---

## Phase 10 - Version 1.0 Review

### Goal

Consolidate lessons learned.

Review:

- API design
- protocol
- batching
- hosting
- SVG support
- state synchronization
- typed APIs

### Deliverables

- 1.0 specification
- architecture documentation
- demo applications

### Success Criteria

- Small API surface.
- Clear mental model.
- Practical usefulness.
- Evidence-based design decisions.

---

# Expected Package Structure

Long-term target:

```text
Dendron.Core

Dendron.WebView2

Dendron.WkWebView
```

Optional:

```text
Arbor.Photino
```

Photino should be retained only if it continues to provide unique value after the native host architecture has been proven.

**Decided 2026-12-16:** the native hosts are proven and `Arbor.Photino` was removed. It was the
only route to Linux, which is put off (see [TODO.md](TODO.md)). Mentions of Photino elsewhere in
this plan record how the project got here.

For other developers these are meant to ship as one package, see Phase 9.5.

---

# Success Criteria

The project is successful if:

- Developers can build desktop applications using HTML, CSS, SVG, and C#.
- Routine DOM manipulation requires no JavaScript.
- SVG works naturally.
- Event handling feels natural.
- HTML and SVG replacement are easy and encouraged.
- The framework remains small and understandable.
- The mental model remains explicit and imperative.
- The command API remains pleasant to use.
- The framework does not require a virtual DOM.
- The framework does not require state synchronization.
- Windows and macOS are supported.
- Architectural decisions are driven by prototype experience rather than assumptions.