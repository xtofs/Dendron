# Arbor Implementation Prompt

Implement the Arbor framework described in PLAN.md.

Read the entire PLAN.md before making architectural decisions.

The plan is authoritative. If implementation choices conflict with the plan, follow the plan.

## Project Goal

Arbor is a lightweight C# ↔ DOM framework for desktop WebView applications.

The framework should provide a command-oriented DOM API that allows C# code to manipulate HTML, CSS, and SVG without requiring application developers to write JavaScript.

Arbor is intentionally simpler than:

- Blazor
- React
- Electron
- MVVM frameworks
- Virtual DOM frameworks

The initial implementation should optimize for:

- Simplicity
- Explicit DOM manipulation
- HTML generation from C#
- SVG support
- Small API surface
- Easy debugging

The framework should feel conceptually similar to jQuery, but exposed through C#.

## Critical Architectural Constraints

### Command-Oriented Design

The framework must be command-oriented.

Preferred usage:

```csharp
UpdateBoard();
UpdateSidebar();
UpdateStatus();
```

where update methods generate HTML or SVG and replace DOM regions.

Do not introduce:

- virtual DOMs
- reactive state systems
- component trees
- state synchronization frameworks
- data binding infrastructure

unless explicitly required by a roadmap phase.

### SVG Is A First-Class Scenario

SVG should work through the existing DOM APIs.

Examples:

```csharp
ui["#board"].Html = svg;
```

```csharp
ui["#piece42"]
    .SetAttribute("transform", transform);
```

No separate SVG rendering layer should be introduced.

### HTML Replacement Is Encouraged

The following is considered a normal operation:

```csharp
ui["#sidebar"].Html = RenderSidebar();
```

Do not optimize prematurely for partial updates or diffing.

### Keep The Host Layer Small

The host abstraction is expected to remain very small.

Current candidate:

```csharp
public interface IWebViewHost
{
    Task ExecuteScriptAsync(string script);

    Task<T?> EvaluateScriptAsync<T>(string script);

    event EventHandler<MessageReceivedEventArgs>
        MessageReceived;
}
```

Do not expand this interface without strong justification.

## Development Strategy

Follow the roadmap.

Do not skip phases.

Each phase should produce a working demonstration.

### Phase 0

Implement a Photino-based spike.

Validate:

- C# → JavaScript
- JavaScript → C#

Do not build abstractions until communication works.

### Phase 0.5

Investigate the minimum host abstraction.

Determine whether Arbor can eventually use:

- WebView2 on Windows
- WKWebView on macOS

directly.

Photino is a prototyping tool, not a strategic dependency.

Document findings.

### Phase 1

Implement:

```csharp
ui["#status"].Text = "...";
```

```csharp
ui["#content"].Html = "...";
```

```csharp
ui["#save"]
    .AddClass("disabled");
```

No batching.

No events.

Keep implementation as small as possible.

### Phase 2

Implement events.

Support:

- click
- input
- change
- keydown
- keyup

Demonstrate bidirectional communication.

### Phase 3

Implement the SVG chessboard demo.

Verify:

- SVG rendering
- SVG updates
- Click handling
- CSS classes
- Attribute manipulation

without requiring SVG-specific APIs.

## APIs To Prototype

The following APIs should be available early:

```csharp
ui["#status"].Text = "Connected";
```

```csharp
ui["#content"].Html = html;
```

```csharp
ui["#save"]
    .AddClass("disabled");
```

```csharp
ui["#save"]
    .RemoveClass("disabled");
```

```csharp
ui["#save"]
    .ToggleClass("disabled");
```

```csharp
ui["#piece"]
    .SetAttribute(
        "transform",
        transform);
```

## JavaScript Runtime

Implement a small runtime injected into the page.

Responsibilities:

- selector resolution
- command execution
- event registration
- event forwarding

The runtime should remain intentionally small.

Prefer clarity over cleverness.

## Project Structure

Start with something similar to:

```text
Arbor.sln

src/
    Arbor.Core/
    Arbor.Photino/

samples/
    Arbor.CounterDemo/
    Arbor.SvgChessDemo/

docs/
```

Do not create additional projects until required.

## Open Design Questions

Leave room for future investigation.

Do not prematurely solve:

### Typed APIs

Examples:

```csharp
ui.Id("save");
```

or

```csharp
ui.SaveButton;
```

These are future design discussions.

Begin with:

```csharp
ui["#save"];
```

### Batching

Do not implement batching yet.

First establish a clean command model.

### State Synchronization

Do not implement state synchronization.

The roadmap explicitly states that the command model is the working hypothesis.

Gather evidence before proposing synchronization systems.

## Deliverables

As implementation progresses, maintain:

- architecture notes
- protocol notes
- design tradeoffs
- lessons learned

Document discoveries that may impact later roadmap phases.

## Success Criteria

A successful early implementation allows a developer to:

```csharp
ui["#board"].Html =
    RenderBoard(game);

ui["#status"].Text =
    "White to move";

ui["#piece42"]
    .AddClass("selected");
```

without writing application-side JavaScript.

Favor the simplest design that satisfies the current roadmap phase.

Do not build future phases in advance.